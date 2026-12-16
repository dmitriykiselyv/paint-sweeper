using System.IO;
using System.Text.RegularExpressions;
using App.Gateways.User;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace App.Tests.Save
{
    [TestFixture]
    public class FileUserGatewayTests
    {
        private string _folder;
        private string _file;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Application.temporaryCachePath, "FileUserGatewayTests");
            _file = Path.Combine(_folder, "profile.json");
            DeleteFolder();
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void DeleteFolder()
        {
            if (Directory.Exists(_folder))
                Directory.Delete(_folder, true);
        }

        [Test]
        public void WhatIsSavedIsRead()
        {
            var gateway = new FileUserGateway(_folder);
            gateway.Profile.LevelIndex = 7;
            gateway.Profile.Attempts.Add(new LevelAttempts { LevelId = "cat", Count = 2 });
            gateway.Profile.Snapshot = new LevelSnapshot { LevelId = "cat", Hearts = 1 };
            gateway.Profile.Snapshot.Board.PaintedCells = new[] { 3, 5 };
            gateway.Save();

            UserProfile profile = new FileUserGateway(_folder).Profile;

            Assert.That(profile.LevelIndex, Is.EqualTo(7));
            Assert.That(profile.Attempts[0].Count, Is.EqualTo(2));
            Assert.That(profile.Snapshot.Hearts, Is.EqualTo(1));
            Assert.That(profile.Snapshot.Board.PaintedCells, Is.EqualTo(new[] { 3, 5 }));
        }

        [Test]
        public void ABrokenSaveFallsBackToThePreviousOne()
        {
            var gateway = new FileUserGateway(_folder);
            gateway.Profile.LevelIndex = 7;
            gateway.Save();
            gateway.Profile.LevelIndex = 8;
            gateway.Save();
            File.WriteAllText(_file, "{ \"LevelIndex\": ");
            LogAssert.Expect(LogType.Error, new Regex("profile.json cannot be read"));

            Assert.That(new FileUserGateway(_folder).Profile.LevelIndex, Is.EqualTo(7));
        }

        [Test]
        public void AFieldMissingInAnOldSaveGetsItsInitialValue()
        {
            File.WriteAllText(_file, "{ \"LevelIndex\": 4 }");

            UserProfile profile = new FileUserGateway(_folder).Profile;

            Assert.That(profile.LevelIndex, Is.EqualTo(4));
            Assert.That(profile.Attempts, Is.Empty);
            Assert.That(profile.Snapshot.LevelId, Is.Empty);
        }
    }
}
