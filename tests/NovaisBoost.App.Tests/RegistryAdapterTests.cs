using System.ComponentModel;
using System.Text;
using Microsoft.Win32;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class RegistryAdapterTests
{
    [Theory]
    [InlineData(0u, RegistryValueType.None)]
    [InlineData(1u, RegistryValueType.String)]
    [InlineData(2u, RegistryValueType.ExpandString)]
    [InlineData(3u, RegistryValueType.Binary)]
    [InlineData(4u, RegistryValueType.Dword)]
    [InlineData(7u, RegistryValueType.MultiString)]
    [InlineData(11u, RegistryValueType.Qword)]
    public void ReadsNativeTypesAndWritesExactBackupBytes(uint type, RegistryValueType kind)
    {
        var tree = new Key();
        var action = Action();
        var adapter = new WindowsRegistry(open: _ => tree);
        var leaf = (Key)tree.Create(action.Path);
        byte[] bytes = type switch
        {
            1 or 2 => Encoding.Unicode.GetBytes("%TEST%\0"),
            4 => [1, 0, 0, 0],
            7 => Encoding.Unicode.GetBytes("apple\0pear\0\0"),
            11 => [4, 3, 2, 1, 0, 0, 0, 0],
            _ => [0, 255, 16]
        };
        leaf.Values["fixture"] = new NativeRegistryValue(type, bytes);
        var state = adapter.Read(action);
        Assert.True(state.KeyExists);
        Assert.Equal(kind, state.Value?.Kind);
        leaf.Values.Clear();
        adapter.Write(action, state);
        Assert.Equal(type, leaf.Values["fixture"].Type);
        Assert.Equal(bytes, leaf.Values["fixture"].Data);
        Assert.Equal(1, leaf.NativeWrites);

        // Older snapshots only carry the projected value.
        adapter.Write(action, state with { Native = null });
        Assert.Equal(type, leaf.Values["fixture"].Type);
        Assert.Equal(bytes, leaf.Values["fixture"].Data);
        Assert.Equal(1, leaf.TypedWrites);
    }

    [Fact]
    public void MissingSegmentsArePrunedOnlyWhenStillEmpty()
    {
        var tree = new Key();
        tree.Create("Software");
        var adapter = new WindowsRegistry(open: _ => tree);
        var action = Action();
        var original = adapter.Read(action);
        Assert.Equal(2, original.MissingSegments);
        Assert.False(original.KeyExists);
        adapter.Write(action, new RegistryState(true, action.Expected));
        Assert.Equal(1, adapter.Read(action).Value!.Value.GetInt32());

        var parent = (Key)tree.Open(@"Software\Vendor")!;
        parent.Values["unrelated"] = new NativeRegistryValue(3, [7]);
        adapter.Write(action, original);
        Assert.Null(tree.Open(action.Path));
        Assert.Same(parent, tree.Open(@"Software\Vendor"));
        Assert.Equal(7, Assert.Single(parent.Values["unrelated"].Data));
        adapter.Write(action, original);
        Assert.NotNull(tree.Open("Software"));
    }

    [Fact]
    public void ConditionalWritePreservesDriverValuesAndOnlyUndoesItsOwnDefault()
    {
        var tree = new Key();
        var adapter = new WindowsRegistry(open: _ => tree);
        var action = Action() with { OnlyIfValueMissing = true };
        var expected = new RegistryState(true, action.Expected);
        var absent = new RegistryState(true, null);
        adapter.Write(action, expected);
        Assert.Null(tree.Open(action.Path));

        var leaf = (Key)tree.Create(action.Path);
        adapter.Write(action, expected);
        Assert.Equal(1, adapter.Read(action).Value!.Value.GetInt32());
        adapter.Write(action, absent);
        Assert.Null(adapter.Read(action).Value);

        leaf.Values[action.ValueName] = new NativeRegistryValue(4, [9, 0, 0, 0]);
        adapter.Write(action, expected);
        adapter.Write(action, absent);
        Assert.Equal(9, adapter.Read(action).Value!.Value.GetInt32());
        Assert.Equal(1, leaf.TypedWrites);
    }

    [Fact]
    public void RacesAndUnknownNativeTypesPreventAnUnsafeBackup()
    {
        var tree = new Key();
        var adapter = new WindowsRegistry(open: _ => tree);
        var action = Action();
        var leaf = (Key)tree.Create(action.Path);
        leaf.Values[action.ValueName] = new NativeRegistryValue(4, [1, 0, 0, 0]);
        leaf.UnstableReads = 1;
        Assert.Equal(1, adapter.Read(action).Value!.Value.GetInt32());
        leaf.UnstableReads = 3;
        Assert.Contains(Strings.T("legacy.80907a21eeea5289"), Assert.Throws<InvalidOperationException>(() => adapter.Read(action)).Message);
        leaf.VanishOnRead = true;
        Assert.Null(adapter.Read(action).Value);
        leaf.VanishOnRead = false;
        leaf.Values[action.ValueName] = new NativeRegistryValue(99, [42]);
        Assert.Contains(action.Path, Assert.Throws<InvalidDataException>(() => adapter.Read(action)).Message);
        Assert.Equal(0, leaf.NativeWrites);
        leaf.QueryError = 5;
        Assert.Equal(5, Assert.Throws<Win32Exception>(() => adapter.Read(action)).NativeErrorCode);
    }

    private static RegistryAction Action() => new(RegistryHiveName.CurrentUser, @"Software\Vendor\Sample", "fixture", RegistryOperation.Set,
        RegistryValue.From(RegistryValueType.Dword, 1));

    private sealed class Key : IRegistryKeyAccess
    {
        private readonly Dictionary<string, Key> _children = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, NativeRegistryValue> Values { get; } = new(StringComparer.OrdinalIgnoreCase);
        public int TypedWrites { get; private set; }
        public int NativeWrites { get; private set; }
        public int QueryError { get; set; }
        public bool VanishOnRead { get; set; }
        public int UnstableReads { get; set; }
        public int ValueCount => Values.Count;
        public int SubKeyCount => _children.Count;

        public IRegistryKeyAccess? Open(string path, bool writable = false)
        {
            Key? key = this;
            foreach (var name in path.Split('\\'))
                key = key?._children.GetValueOrDefault(name);
            return key;
        }

        public IRegistryKeyAccess Create(string path)
        {
            var key = this;
            foreach (var name in path.Split('\\'))
            {
                if (!key._children.TryGetValue(name, out var child))
                    key._children.Add(name, child = new Key());
                key = child;
            }
            return key;
        }

        public void DeleteChild(string path)
        {
            var index = path.LastIndexOf('\\');
            var parent = index < 0 ? this : (Key?)Open(path[..index]);
            parent?._children.Remove(path[(index + 1)..]);
        }

        public void DeleteValue(string name) => Values.Remove(name);

        public void SetValue(string name, object data, RegistryValueKind kind)
        {
            TypedWrites++;
            var bytes = data switch
            {
                string text => Encoding.Unicode.GetBytes(text + '\0'),
                string[] strings => Encoding.Unicode.GetBytes(string.Join('\0', strings) + "\0\0"),
                int number => BitConverter.GetBytes(number),
                long number => BitConverter.GetBytes(number),
                byte[] raw => raw,
                _ => throw new ArgumentException("fixture received unsupported input", nameof(data))
            };
            Values[name] = new NativeRegistryValue(kind == RegistryValueKind.None ? 0u : (uint)kind, bytes);
        }

        public int SetNative(string name, NativeRegistryValue value)
        {
            NativeWrites++;
            Values[name] = value;
            return 0;
        }

        public int Query(string name, out uint type, byte[]? data, ref int length)
        {
            type = 0;
            if (QueryError != 0)
                return QueryError;
            if (!Values.TryGetValue(name, out var value) || data is not null && VanishOnRead)
                return 2;
            type = value.Type;
            length = value.Data.Length;
            if (data is not null)
            {
                if (UnstableReads > 0)
                {
                    UnstableReads--;
                    return 234;
                }
                value.Data.CopyTo(data, 0);
            }
            return 0;
        }
        public void Dispose() { }
    }
}
