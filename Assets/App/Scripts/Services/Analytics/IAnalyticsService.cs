namespace App.Services.Analytics
{
    public interface IAnalyticsService
    {
        void Track(string eventName, params (string Name, object Value)[] parameters);
    }
}
