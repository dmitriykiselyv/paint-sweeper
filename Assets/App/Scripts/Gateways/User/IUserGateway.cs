namespace App.Gateways.User
{
    public interface IUserGateway
    {
        /// <summary>The same object every time: change it and call <see cref="Save"/>.</summary>
        UserProfile Profile { get; }

        void Save();
    }
}
