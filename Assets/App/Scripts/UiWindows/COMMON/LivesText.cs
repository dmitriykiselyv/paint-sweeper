namespace App.UI.Common
{
    public static class LivesText
    {
        /// <summary>"+1 life", "+2 lives".</summary>
        public static string Gain(int count) => count == 1 ? "+1 life" : $"+{count} lives";
    }
}
