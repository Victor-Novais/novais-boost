namespace NovaisBoost.Core;

public enum GuidedStep { Terms, Diagnosis, Recommendation, Review, Apply, Prove }

/// <summary>
/// F39.1: the guided first run, terms → diagnosis → recommended plan → review → apply → prove, asks the user for at most three decisions
/// (accept the terms, apply the plan, run the proof); everything else is shown, not asked.
/// </summary>
public static class GuidedSetup
{
    public const int MaxDecisions = 3;

    public static IReadOnlyList<GuidedStep> Steps { get; } = [GuidedStep.Terms, GuidedStep.Diagnosis, GuidedStep.Recommendation, GuidedStep.Review, GuidedStep.Apply, GuidedStep.Prove];

    /// <summary>Terms, applying and proving are the only steps that wait for a yes or no.</summary>
    public static bool IsDecision(GuidedStep step) => step is GuidedStep.Terms or GuidedStep.Apply or GuidedStep.Prove;

    public static int Decisions => Steps.Count(IsDecision);

    /// <summary>The level the assistant recommends: the safe one, valid on any PC; the user can go further in the menu.</summary>
    public static TweakLevel RecommendedLevel => TweakLevel.Safe;

    public static bool ShouldOffer(AppSettings settings) => settings.GuidedSetupDone != true;
}
