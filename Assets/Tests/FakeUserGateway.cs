using App.Gateways.User;
using UnityEngine;

namespace App.Tests
{
    internal class FakeUserGateway : IUserGateway
    {
        private string _saved;

        public UserProfile Profile { get; private set; } = new UserProfile();

        public void Save() => _saved = JsonUtility.ToJson(Profile);

        /// <summary>What was not saved is lost, like in a real start of the app.</summary>
        public void Reload()
        {
            if (_saved != null)
                Profile = JsonUtility.FromJson<UserProfile>(_saved);
        }
    }
}
