using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace IThinker.GameChat.Tests
{
    public sealed class GameChatConfigurationTests
    {
        [Test]
        public void SnapshotCopiesCallerDataAndRoundTripsUntrustedText()
        {
            var configuration = new GameChatConfiguration { Guidance = "A \"quote\", \\path,\n雪 😃" };
            var state = new Dictionary<string, string> { ["location"] = "Harbor\t\"}" };
            var snapshot = GameChatPayload.Create(configuration, state);
            var expectedGuidance = configuration.Guidance;
            var expectedLocation = state["location"];

            configuration.Guidance = "Changed";
            configuration.AllowedProviders[0] = GameChatProvider.Claude;
            state["location"] = "Changed";
            var decoded = JsonUtility.FromJson<DecodedPayload>(Encoding.UTF8.GetString(snapshot.Body));

            Assert.That(decoded.protocolVersion, Is.EqualTo(1));
            Assert.That(decoded.guidance, Is.EqualTo(expectedGuidance));
            Assert.That(decoded.state.location, Is.EqualTo(expectedLocation));
            Assert.That(decoded.allowedProviders, Is.EqualTo(new[] { "chatgpt", "claude" }));
            Assert.That(snapshot.Configuration.AllowedProviders[0], Is.EqualTo(GameChatProvider.ChatGpt));
            var nullCharacter = GameChatPayload.Create(new GameChatConfiguration { Guidance = "\u0000" }, null);
            Assert.That(Encoding.UTF8.GetString(nullCharacter.Body), Does.Contain("\"guidance\":\"\\u0000\""));
        }

        [Test]
        public void AggregateUtf8LimitRejectsIndividuallyValidValues()
        {
            var state = new Dictionary<string, string>();
            for (var i = 0; i < 11; i++) state.Add("entry" + i, new string('界', 2048));
            Assert.Throws<ArgumentException>(() => GameChatPayload.Create(new GameChatConfiguration(), state));
        }

        [Test]
        public void SnapshotRejectsExcessEntriesAndNullValues()
        {
            var state = new Dictionary<string, string>();
            for (var i = 0; i < 33; i++) state.Add("entry" + i, "");
            Assert.Throws<ArgumentException>(() => GameChatPayload.Create(new GameChatConfiguration(), state));
            state.Clear();
            state.Add("location", null);
            Assert.Throws<ArgumentException>(() => GameChatPayload.Create(new GameChatConfiguration(), state));
        }

        [Test]
        public void SnapshotRejectsUnpairedSurrogates()
        {
            foreach (var guidance in new[] { "\ud800", "\udc00", "\ud800x" })
                Assert.Throws<ArgumentException>(() => GameChatPayload.Create(
                    new GameChatConfiguration { Guidance = guidance }, null));
        }

        [Test]
        public void ConfigurationRejectsUnrecognizedAndDuplicateProviders()
        {
            var configuration = new GameChatConfiguration
            {
                AllowedProviders = new[] { (GameChatProvider)99 }
            };
            Assert.Throws<ArgumentException>(() => GameChatPayload.Create(configuration, null));
            configuration.AllowedProviders = new[] { GameChatProvider.Muse };
            Assert.Throws<ArgumentException>(() => GameChatPayload.Create(configuration, null));
            configuration.AllowedProviders = new[] { GameChatProvider.Claude, GameChatProvider.Claude };
            Assert.Throws<ArgumentException>(() => GameChatPayload.Create(configuration, null));
        }

        [Test]
        public void ProviderAllowlistSupportsWebsiteFallbacksAndRejectsExcludedProviders()
        {
            var providers = new[] { GameChatProvider.Gemini, GameChatProvider.Grok, GameChatProvider.DeepSeek };
            var payload = GameChatPayload.Create(new GameChatConfiguration { AllowedProviders = providers }, null);
            var decoded = JsonUtility.FromJson<DecodedPayload>(Encoding.UTF8.GetString(payload.Body));
            Assert.That(decoded.allowedProviders, Is.EqualTo(new[] { "gemini", "grok", "deepseek" }));
            var gameObject = new GameObject("Game Chat provider test");
            try
            {
                var launcher = gameObject.AddComponent<GameChatLauncher>();
                launcher.Configure(new GameChatConfiguration { AllowedProviders = providers });
                launcher.OpenChat(GameChatProvider.Grok);
                Assert.That(launcher.SelectedProvider, Is.EqualTo(GameChatProvider.Grok));
                Assert.Throws<ArgumentException>(() => launcher.OpenChat(GameChatProvider.ChatGpt));
                Assert.Throws<ArgumentException>(() => launcher.OpenChat(GameChatProvider.Muse));
            }
            finally { UnityEngine.Object.DestroyImmediate(gameObject); }
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(-1)]
        public void ConfigurationRejectsInvalidUiDimensions(float width)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GameChatPayload.Create(
                new GameChatConfiguration { Width = width }, null));
        }

        [Test]
        public void FailedRuntimeReplacementPreservesPriorAllowlistAndSelection()
        {
            var gameObject = new GameObject("Game Chat test");
            try
            {
                var launcher = gameObject.AddComponent<GameChatLauncher>();
                launcher.Configure(new GameChatConfiguration
                {
                    AllowedProviders = new[] { GameChatProvider.Claude }
                });
                var next = new GameChatConfiguration
                {
                    AllowedProviders = new[] { GameChatProvider.ChatGpt }
                };
                Assert.Throws<InvalidOperationException>(() => launcher.Configure(next, new ThrowingStateProvider()));
                Assert.That(launcher.SelectedProvider, Is.EqualTo(GameChatProvider.Claude));
                Assert.Throws<ArgumentException>(() => launcher.OpenChat(GameChatProvider.ChatGpt));

                launcher.Configure(next);
                next.AllowedProviders[0] = GameChatProvider.Claude;
                Assert.That(launcher.SelectedProvider, Is.EqualTo(GameChatProvider.ChatGpt));
                Assert.Throws<ArgumentException>(() => launcher.OpenChat(GameChatProvider.Claude));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Serializable]
        private sealed class DecodedPayload
        {
            public int protocolVersion;
            public string guidance;
            public string[] allowedProviders;
            public DecodedState state;
        }

        [Serializable]
        private sealed class DecodedState
        {
            public string location;
        }

        private sealed class ThrowingStateProvider : IGameStateProvider
        {
            public IReadOnlyDictionary<string, string> CaptureSnapshot()
            {
                throw new InvalidOperationException("Snapshot unavailable");
            }
        }
    }
}
