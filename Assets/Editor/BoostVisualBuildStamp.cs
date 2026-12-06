using UnityEditor;
namespace LogRush.Editor {
    // A new editor compilation unit ensures cached editor/player layouts are refreshed together.
    [InitializeOnLoad]internal static class BoostVisualBuildStamp {
        static BoostVisualBuildStamp(){var runtimeType=typeof(LogRush.BoostVisualReport);}
    }
}
