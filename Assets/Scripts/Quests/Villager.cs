using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    public enum VillagerId { Toma, Ponta, Hane, Kame, Gama, Koto }

    /// <summary>Someone you can talk to. What they say depends on how far the story has come.</summary>
    public class Villager : MonoBehaviour, IInteractable
    {
        [SerializeField] private VillagerId who;
        [SerializeField] private int place;          // Toma turns up in several places
        [SerializeField] private float headHeight = 2f;

        private CharacterMotion _motion;
        private SamuraiCatController _cat;
        private Transform _mark;
        private float _facing = -1f;

        /// <summary>Somebody else moves this person for a moment.</summary>
        public bool Busy { get; set; }
        public CharacterMotion Motion => _motion;
        public string DisplayName => VillageScript.NameOf(who);
        public Vector3 HeadPoint => transform.position + Vector3.up * headHeight;

        public void Configure(VillagerId id, int where, float head) { who = id; place = where; headHeight = head; }

        private void Start()
        {
            _motion = GetComponent<CharacterMotion>();
            _cat = FindAnyObjectByType<SamuraiCatController>();
            _mark = transform.Find("QuestMark");
        }

        private void Update()
        {
            if (_cat == null) return; if (Busy) { if (_mark != null) _mark.gameObject.SetActive(false); return; }
            float dx = _cat.transform.position.x - transform.position.x;
            if (Mathf.Abs(dx) < 11f && Mathf.Abs(dx) > 0.4f) _facing = Mathf.Sign(dx);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _facing > 0f ? 90f : -90f, 0f), Time.deltaTime * 6f);
            if (_motion != null) _motion.LookAt = Mathf.Abs(dx) < 11f ? _cat.transform : null;
            if (_mark != null)
            {
                bool has = VillageScript.HasNews(who, place);
                if (_mark.gameObject.activeSelf != has) _mark.gameObject.SetActive(has);
                if (has)
                {
                    _mark.position = HeadPoint + Vector3.up * (0.75f + Mathf.Sin(Time.time * 2.4f) * 0.10f);
                    _mark.rotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.6f) * 40f, 0f);
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<SamuraiCatController>(out var cat)) cat.SetNearbyInteractable(this, $"Press [E] to talk to *{DisplayName}*");
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<SamuraiCatController>(out var cat)) cat.ClearNearbyInteractable(this);
        }

        public void Interact(SamuraiCatController player)
        {
            if (!player.IsGrounded || DialogueUI.Instance == null) return;
            var talk = VillageScript.Talk(who, place);
            DialogueUI.Instance.Play(this, talk.lines, () =>
            {
                talk.after?.Invoke();
                if (GameManager.Instance != null && player.Reaches(this)) // the cat may have slid out of earshot while they talked
                    player.SetNearbyInteractable(this, $"Press [E] to talk to *{DisplayName}*");
            });
        }
    }

    /// <summary>Everything the villagers say. *Stars* mark the words that shine.</summary>
    public static class VillageScript
    {
        public struct Conversation { public List<string> lines; public Action after; }

        public static string NameOf(VillagerId v)
        {
            switch (v)
            {
                case VillagerId.Toma: return "Master Toker";
                case VillagerId.Ponta: return "Ponta";
                case VillagerId.Hane: return "Hane";
                case VillagerId.Kame: return "Old Kame";
                case VillagerId.Gama: return "Gama";
                default: return "Mama Koto";
            }
        }

        private static string QuestOf(VillagerId v)
        {
            switch (v)
            {
                case VillagerId.Ponta: return "lanterns";
                case VillagerId.Hane: return "letters";
                case VillagerId.Kame: return "melody";
                case VillagerId.Gama: return "drum_run";
                case VillagerId.Koto: return "kittens";
                default: return "";
            }
        }

        /// <summary>Shows a golden note over the head when there is something new to hear.</summary>
        public static bool HasNews(VillagerId v, int place)
        {
            if (v == VillagerId.Toma) return !ArpeggioSession.HasFlag("met_toma_" + place);
            string q = QuestOf(v);
            return !ArpeggioSession.HasFlag("q_on_" + q) || (Quests.IsDone(q) && !ArpeggioSession.HasFlag("thanked_" + q));
        }

        private static Conversation Say(Action after, params string[] lines) => new Conversation { lines = new List<string>(lines), after = after };

        public static Conversation Talk(VillagerId v, int place)
        {
            if (v == VillagerId.Toma) return Toma(place);
            string q = QuestOf(v);
            if (!ArpeggioSession.HasFlag("q_on_" + q)) return Offer(v, q);
            if (!Quests.IsDone(q)) return Reminder(v);
            bool first = !ArpeggioSession.HasFlag("thanked_" + q);
            ArpeggioSession.SetFlag("thanked_" + q);
            return Thanks(v, first);
        }

        private static Conversation Toma(int place)
        {
            string met = "met_toma_" + place; bool first = !ArpeggioSession.HasFlag(met); ArpeggioSession.SetFlag(met);
            Action dojo = () => MenuUI.Instance?.OpenDojo();
            switch (place)
            {
                case 0:
                    if (first) return Say(() => Quests.Start("first_note"),
                        "There you are. I tuned this instrument twice while I waited, and it still sounds lonely.",
                        "The *Guardian of Silence* took a voice from every town. *Re*, *Mi*, *Sol*, *La*. By morning even the river had forgotten its song.",
                        "He missed one. *Do* was asleep in your flute, and nobody steals what they cannot hear.",
                        "The path sleeps under that water. Go to the shore, play *Do*, and listen to who answers.",
                        "That is the whole first lesson: *play one honest note, then listen*.");
                    if (!ArpeggioSession.HasFlag(DoStoneBridge.Flag)) return Say(null, "The shore, Kuro-Neko. Stand by the great golden note and play *Do*.");
                    return Say(dojo, "Good. You heard it, did you not? The stones were not under the water. They were under the *silence*.", "Bring me the *echoes* you gather, and I will turn them into technique.");
                case 1:
                    if (first) return Say(() => { Quests.Start("raiders"); dojo(); },
                        "He spent years learning to leap. He never spent one day learning to *listen*.",
                        "I did not see him, little one. I heard the moment the song *held its breath*.",
                        "The raiders were musicians once. Now every sound hurts them, so they strike at it.",
                        "Teach *eight* of them to listen. When they fall, their voices return as *echoes*. Bring those to me.");
                    return Say(dojo, Quests.IsDone("raiders") ? "Eight raiders, and the road is quieter in the right way. Well played." : "Strike on the beat, not on the anger. What shall we practise?");
                case 2:
                    if (first) return Say(dojo,
                        "Hear that? A waterfall is a drum roll that never ends. And yet the *heart* of this one has stopped.",
                        "Three *golden bells*. The high one will laugh at your sword. Send it an *arc* instead.");
                    return Say(dojo, "Harmony is not everyone playing the same note. It is everyone *leaving room* for the others.");
                case 3:
                    if (first) return Say(dojo,
                        "Shh. Whisper here. Not for the kittens. For the harp that is hiding behind them.",
                        "You have four voices now, or nearly. Do you notice how different *silence* sounds when you know what is missing?");
                    return Say(dojo, "A rest is also music. Sit a moment, then go on.");
                default:
                    if (first) return Say(dojo,
                        "This is as far as a teacher may walk.",
                        "He was my student too, once. He wanted a world without *wrong notes*, so he took all of them away.",
                        "Do not hate him. Play the lullaby so well that he *remembers* it.");
                    return Say(dojo, "Five voices, one breath. Go on. I will be listening.");
            }
        }

        private static Conversation Offer(VillagerId v, string q)
        {
            Action go = () => Quests.Start(q);
            switch (v)
            {
                case VillagerId.Ponta: return Say(go,
                    "Careful, careful! Mind the paste! Oh. A customer. No, wait. A *hero*? Even worse. Heroes never pay.",
                    "My lanterns used to light themselves whenever the boatmen played. No flute, no flame. *Four* of them are still dark, up on the roofs and by the shore.",
                    "They need a good clean note to wake up. Give each one a tap with that shiny sword, would you? *Gently!*");
                case VillagerId.Hane: return Say(go,
                    "Hold still. Name? Kuro-Neko. Hm. No letter for you. There is *never* a letter for you.",
                    "The storm of silence shook my bag open. *Five song letters*, gone over the roofs, the falls, the bamboo and the clouds.",
                    "A letter without its song is only paper. If you see one shining, bring it down for me. I will find the ones who wait.");
                case VillagerId.Kame: return Say(() => { Quests.Start(q); SongStones.Instance?.Sing(1.2f); },
                    "Sit. Or stand. I have been standing for ninety years, and I recommend it.",
                    "These five stones once sang the temple awake. They know *one melody*, but they will not start alone.",
                    "They will sing to you. *Listen* until they finish, then play them in the same order. Take your time. Stones do.");
                case VillagerId.Gama: return Say(go,
                    "DUM-ka-ka-DUM! Ha! Did you hear that? *Nothing* chased it! Oh, how I have missed noise!",
                    "The hollow spirit eats rhythm. But a rhythm that *never stops*? That one it cannot swallow.",
                    "Cross the rafts ahead without falling, not even once, and I will teach you how the wind keeps time.");
                default: return Say(go,
                    "Oh, a visitor. Please, walk on your toes. No. No, what am I saying? *Stamp!* Shout! It makes no difference.",
                    "I sang my *three little ones* to sleep, the night the harp was stolen. I never learned a song that wakes them.",
                    "You smell of flutes and rain. Perhaps they will open their eyes for *you*.");
            }
        }

        private static Conversation Reminder(VillagerId v)
        {
            switch (v)
            {
                case VillagerId.Ponta: return Say(null, "Look for the grey ones. A lantern without light always looks a little embarrassed.");
                case VillagerId.Hane: return Say(null, "They shine blue at the edges. If the wind has any manners, it left them somewhere *you* can climb to.");
                case VillagerId.Kame: return Say(() => SongStones.Instance?.Sing(0.6f), "Again? Good. Nobody hears a song the first time. *Listen.*");
                case VillagerId.Gama: return Say(null, "The second run! From my island to the far shore! No falling! DUM-ka-ka-*GO!*");
                default: return Say(null, "The smallest one is on the first cloud. She always was the first to fall asleep, and the last to admit it.");
            }
        }

        private static Conversation Thanks(VillagerId v, bool first)
        {
            switch (v)
            {
                case VillagerId.Ponta: return first ? Say(null, "All four! Look at them, showing off! The boatmen will see the shore from *miles* away.", "Here, I put a spare flame in your pack. It does not burn. It only *hums*.") : Say(null, "If you ever need a lantern shaped like a cat, I have made eleven. By accident.");
                case VillagerId.Hane: return first ? Say(null, "Five. All five. The last one is thirty years old, you know. She still asks me about it every spring.", "I looked in my bag again. There *was* something for you, at the very bottom. It only says: *keep going*.") : Say(null, "No letter today. But I am looking now.");
                case VillagerId.Kame: return first ? Say(null, "Hm. Hmmm. Yes. That is how my grandmother sang it. A little faster. She was only two hundred.", "You did not play *at* them. You answered. Remember that at the summit.") : Say(null, "They hum in their sleep now. So do I, they tell me.");
                case VillagerId.Gama: return first ? Say(null, "I HEARD IT! Your feet! Never missed a beat! The spirit choked on it!", "The wind is the same, friend. *Never land, only pass.*") : Say(null, "DUM-ka-ka-DUM! That one is named after you! They are *all* named after you!");
                default: return first ? Say(null, "They are up. They are *all* up, and one of them has already eaten my slipper.", "Take this warmth with you. A mother always makes a little too much.") : Say(null, "Listen to that racket. Isn't it *beautiful*?");
            }
        }
    }
}
