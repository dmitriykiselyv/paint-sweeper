namespace App.UI.Toast
{
    public interface IToastView
    {
        /// <summary>Shows a short message over everything. A new one replaces the old.</summary>
        void Show(string text, float delay = 0f);
    }
}
