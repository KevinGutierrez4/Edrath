using System.Collections;
using Edrath.Audio;
using Edrath.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Edrath.Tests
{
    public sealed class ConversationSoundJourneyTests
    {
        [UnityTest] public IEnumerator ConversationVoiceStartsOncePausesClosesAndUsesVoiceOptionsChannel()
        {
            var owner=new GameObject("ConversationSoundFixture");var voice=NpcConversationAudio.For(owner);bool open=true;float previous=Time.timeScale;
            try{
                Time.timeScale=1;voice.Speak(1,"Busco tres ingredientes para una cura olvidada.",Vector3.zero,()=>open);voice.Tick();
                Assert.That(voice.SyllablesPlayed,Is.EqualTo(1));Assert.That(voice.IsSpeaking,Is.True);Assert.That(voice.Speaker,Is.EqualTo(1));
                var source=owner.GetComponentInChildren<AudioSource>();Assert.That(source.clip,Is.SameAs(GameAudioBank.Conversation(1)));Assert.That(source.GetComponent<EdrathAudioChannel>(),Is.Not.Null);
                Time.timeScale=0;voice.Tick();int count=voice.SyllablesPlayed;yield return null;voice.Tick();Assert.That(voice.SyllablesPlayed,Is.EqualTo(count));
                Time.timeScale=1;voice.Tick();open=false;voice.Tick();Assert.That(voice.IsSpeaking,Is.False);Assert.That(source.isPlaying,Is.False);
                voice.Speak(0,"Las raíces no me dejan salir.",Vector3.zero,()=>open);voice.Tick();Assert.That(voice.SyllablesPlayed,Is.EqualTo(count));
                open=true;voice.Speak(3,"Equipo disponible",Vector3.zero,()=>open);voice.Tick();Assert.That(source.clip,Is.SameAs(GameAudioBank.Conversation(3)));
                owner.SetActive(false);Assert.That(voice.IsSpeaking,Is.False);Assert.That(source.isPlaying,Is.False);
            }finally{Time.timeScale=previous;Object.Destroy(owner);}
        }
    }
}
