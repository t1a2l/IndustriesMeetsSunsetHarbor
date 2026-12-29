using UnityEngine;

namespace IndustriesMeetsSunsetHarbor.UI
{
    /// <summary>How the panels show a quality: 0 is low, 1 is medium and 2 is high.</summary>
    public static class QualityDisplay
    {
        public static readonly Color32[] Colors =
        [
            new Color32(205, 127, 50, 255), // Bronze
            new Color32(192, 192, 192, 255), // Silver
            new Color32(255, 215, 0, 255) // Gold
        ];

        public static readonly string[] Names = ["Low", "Med", "High"];

        public static readonly string[] Stars = ["★", "★★", "★★★"];
    }
}
