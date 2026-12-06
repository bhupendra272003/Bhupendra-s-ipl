using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class CommentarySpeechPolicyTests
    {
        [Test]
        public void RoutineDeliveryIsNotSpoken()
        {
            Assert.IsFalse(CommentarySpeechPolicy.ShouldSpeak(
                CommentarySpeechPriority.Normal, true, true, "A quiet dot ball."));
        }

        [Test]
        public void ImportantMomentIsSpokenWhenVoiceIsReady()
        {
            Assert.IsTrue(CommentarySpeechPolicy.ShouldSpeak(
                CommentarySpeechPriority.Important, true, true, "A magnificent six!"));
        }

        [Test]
        public void DisabledVoiceSuppressesImportantMoment()
        {
            Assert.IsFalse(CommentarySpeechPolicy.ShouldSpeak(
                CommentarySpeechPriority.Important, false, true, "Wicket!"));
        }

        [Test]
        public void MissingOfflineVoiceSuppressesSpeechWithoutBlockingText()
        {
            Assert.IsFalse(CommentarySpeechPolicy.ShouldSpeak(
                CommentarySpeechPriority.Important, true, false, "Wicket!"));
        }

        [Test]
        public void EmptyCommentaryIsNeverSpoken()
        {
            Assert.IsFalse(CommentarySpeechPolicy.ShouldSpeak(
                CommentarySpeechPriority.Important, true, true, " "));
        }
    }
}