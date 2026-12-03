using System.Runtime.InteropServices;
using NovaisBoost.App;
using NovaisBoost.Core;
using Xunit;

namespace NovaisBoost.App.Tests;

public sealed class NvidiaDrsTests
{
    private const uint Setting = 0x10AF;
    private const string Game = "game.exe";

    [Fact]
    public void GlobalSettingCanBeReadChangedAndRestoredToDefault()
    {
        var driver = new DriverFixture();
        var settings = new NvidiaDrs(driver);
        Assert.Equal(new NvidiaSettingState(false, 0), settings.Read(Setting));
        Assert.Equal(["load", "close"], driver.SessionEvents);

        settings.Write(Setting, new NvidiaSettingState(true, uint.MaxValue));
        Assert.Equal(["load", "save", "close"], driver.SessionEvents.TakeLast(3));
        Assert.Equal(new NvidiaSettingState(true, uint.MaxValue), settings.Read(Setting));

        settings.Write(Setting, new NvidiaSettingState(false, 0));
        settings.Write(Setting, new NvidiaSettingState(false, 0));
        Assert.Equal(new NvidiaSettingState(false, 0), settings.Read(Setting));
    }

    [Fact]
    public void CustomGameProfileIsCreatedAndRemovedOnRevert()
    {
        var driver = new DriverFixture();
        var settings = new NvidiaDrs(driver);
        Assert.Equal(new NvidiaProfileState(false, false, 0), settings.Read(Game, Setting));

        settings.Write(Game, Setting, new NvidiaProfileState(true, true, 12));
        Assert.Equal("NOVAIS boost - game.exe", driver.ProfileName);
        Assert.Equal(Game, driver.Application);
        Assert.Equal(new NvidiaProfileState(true, true, 12), settings.Read(Game, Setting));

        settings.Write(Game, Setting, new NvidiaProfileState(true, false, 0));
        Assert.Equal(new NvidiaProfileState(true, false, 0), settings.Read(Game, Setting));

        settings.Write(Game, Setting, new NvidiaProfileState(false, false, 0));
        Assert.Null(driver.Application);
        Assert.Equal(new NvidiaProfileState(false, false, 0), settings.Read(Game, Setting));
    }

    [Fact]
    public void RevertAndUninstallPreserveExternalProfiles()
    {
        var driver = new DriverFixture { ProfileName = "Driver profile", Application = Game, Value = 7 };
        var settings = new NvidiaDrs(driver);
        settings.Write(Game, Setting, new NvidiaProfileState(false, false, 0));
        Assert.Equal("Driver profile", driver.ProfileName);
        Assert.Null(driver.Value);
        Assert.Equal(0, settings.RemoveOwnProfiles());

        driver.ProfileName = "NOVAIS boost - game.exe";
        Assert.Equal(1, settings.RemoveOwnProfiles());
        Assert.Null(driver.ProfileName);
    }

    [Fact]
    public void DriverFailureClosesSessionWithoutSavingAndUnavailableDoesNotStartOne()
    {
        var driver = new DriverFixture { LoadStatus = -14 };
        var settings = new NvidiaDrs(driver);
        Assert.Contains("NVAPI -14", Assert.Throws<InvalidOperationException>(() =>
            settings.Write(Setting, new NvidiaSettingState(true, 10))).Message);
        Assert.Equal(["load", "close"], driver.SessionEvents);

        driver = new DriverFixture { Installed = false };
        settings = new NvidiaDrs(driver);
        Assert.Contains("NVAPI", Assert.Throws<InvalidOperationException>(() => settings.Read(Setting)).Message);
        Assert.Equal(0, settings.RemoveOwnProfiles());
        Assert.Empty(driver.SessionEvents);
    }

    private sealed class DriverFixture : INvidiaDriver
    {
        public List<string> SessionEvents { get; } = [];
        public uint? Value { get; set; }
        public string? Application { get; set; }
        public string? ProfileName { get; set; }
        public bool Installed { get; init; } = true;
        public int LoadStatus { get; init; }

        public T Function<T>(uint id) where T : Delegate
        {
            Delegate entry = id switch
            {
                0x0150E828 => new NvidiaDrs.InitializeFn(() => Installed ? 0 : -1),
                0x0694D52E => new NvidiaDrs.CreateSessionFn(CreateSession),
                0x375DBD6B => new NvidiaDrs.SessionFn(_ => Record("load", LoadStatus)),
                0xFCBC7E14 => new NvidiaDrs.SessionFn(_ => Record("save")),
                0xDAD9CFF8 => new NvidiaDrs.SessionFn(_ => Record("close")),
                0xDA8466A0 => new NvidiaDrs.GetBaseProfileFn(BaseProfile),
                0x73BF8338 => new NvidiaDrs.GetSettingFn(GetSetting),
                0x577DD202 => new NvidiaDrs.SetSettingFn(SetSetting),
                0xE4A26362 => new NvidiaDrs.DeleteSettingFn(DeleteSetting),
                0xEEE566B2 => new NvidiaDrs.FindApplicationFn(FindApplication),
                0x61CD6FD6 => new NvidiaDrs.ProfileInfoFn(ReadProfile),
                0xCC176068 => new NvidiaDrs.CreateProfileFn(CreateProfile),
                0x4347A9DE => new NvidiaDrs.CreateApplicationFn(CreateApplication),
                0x17093206 => new NvidiaDrs.DeleteProfileFn(DeleteProfile),
                0xBC371EE0 => new NvidiaDrs.EnumProfilesFn(Enumerate),
                _ => throw new InvalidOperationException($"Unexpected NVAPI id {id:X8}")
            };
            return (T)entry;
        }

        private int Record(string name, int result = 0)
        {
            SessionEvents.Add(name);
            return result;
        }

        private static int CreateSession(out IntPtr session)
        {
            session = new IntPtr(1);
            return 0;
        }

        private static int BaseProfile(IntPtr session, out IntPtr profile)
        {
            profile = new IntPtr(2);
            return 0;
        }

        private int GetSetting(IntPtr session, IntPtr profile, uint id, IntPtr setting)
        {
            Assert.Equal(Setting, id);
            if (Value is not { } value)
                return -160;
            Marshal.WriteInt32(setting, 8220, unchecked((int)value));
            return 0;
        }

        private int SetSetting(IntPtr session, IntPtr profile, IntPtr setting)
        {
            Assert.Equal(Setting, (uint)Marshal.ReadInt32(setting, 4100));
            Assert.Equal(0, Marshal.ReadInt32(setting, 4104));
            Value = unchecked((uint)Marshal.ReadInt32(setting, 8220));
            return 0;
        }

        private int DeleteSetting(IntPtr session, IntPtr profile, uint id)
        {
            Assert.Equal(Setting, id);
            var result = Value.HasValue ? 0 : -160;
            Value = null;
            return result;
        }

        private int FindApplication(IntPtr session, string app, out IntPtr profile, IntPtr data)
        {
            profile = new IntPtr(3);
            return app == Application ? 0 : -166;
        }

        private int ReadProfile(IntPtr session, IntPtr profile, IntPtr data)
        {
            var name = (ProfileName ?? "").ToCharArray();
            Marshal.Copy(name, 0, data + 4, name.Length);
            return 0;
        }

        private int CreateProfile(IntPtr session, IntPtr data, out IntPtr profile)
        {
            ProfileName = Marshal.PtrToStringUni(data + 4);
            profile = new IntPtr(3);
            return 0;
        }

        private int CreateApplication(IntPtr session, IntPtr profile, IntPtr data)
        {
            Application = Marshal.PtrToStringUni(data + 8);
            return 0;
        }

        private int DeleteProfile(IntPtr session, IntPtr profile)
        {
            ProfileName = null;
            Application = null;
            Value = null;
            return 0;
        }

        private int Enumerate(IntPtr session, uint index, out IntPtr profile)
        {
            profile = new IntPtr(3);
            return index == 0 && ProfileName is not null ? 0 : -7;
        }
    }
}
