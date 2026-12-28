using System.Collections;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Cutscene pembuka: rumah, pertengkaran, tamparan, lalu lift yang naik ke lantai yang tidak ada.</summary>
    public class IntroDirector : CutsceneDirector
    {
        [Header("Kamar")]
        public MotherPose mother;
        public GameObject roomSet, corridorSet;
        [Tooltip("Matahari senja, dan lampu yang melempar bayangan ke dinding")] public Light sun, shadowLamp;
        [Tooltip("Cahaya pantulan ruangan, dan cahaya yang jatuh ke foto di lantai")] public Light bounce, floorLight;
        public ShadowActor son, motherShadow;
        public AudioSource quarrel;
        public Transform photo;
        [Tooltip("Letak foto setelah jatuh")] public Transform photoFallen;
        public GameObject photoCrack;

        [Header("Lorong dan lift")]
        public LiftCabin cabin;
        public AudioSource footsteps;
        public Transform hand;
        [Tooltip("Letak tangan saat menunggu dan saat menekan tombol")] public Transform handAway, handPress;

        [Header("Suara")]
        public AudioClip slap;
        public AudioClip ringing, glass, bell, doors, button, spark;

        protected override void Awake()
        {
            base.Awake();
            corridorSet.SetActive(false);
            shadowLamp.enabled = floorLight.enabled = false;
            photoCrack.SetActive(false);
            son.gameObject.SetActive(false);
            motherShadow.gameObject.SetActive(false);
            hand.gameObject.SetActive(false);
        }

        protected override IEnumerator Story()
        {
            yield return Room();
            yield return Quarrel();
            yield return Fallen();
            yield return Corridor();
            yield return Lift();
        }

        IEnumerator Room()
        {
            Shot("kamar");
            yield return Wait(0.8f);
            yield return screen.Fade(0f, 2.2f);
            yield return Wait(1.4f);
            yield return screen.Say("Ibu", "Kamu baru pulang? Ibu tunggu dari tadi.");
            yield return Wait(0.4f);
            yield return screen.Say("Aku", "Cuma ambil barang. Aku pergi lagi.");
            Shot("meja");
            yield return Wait(1.6f);
            yield return screen.Say("Ibu", "Makan dulu, Nak. Sudah Ibu siapkan.");
            yield return Wait(0.3f);
            yield return screen.Say("Aku", "Berhenti mengurusi aku, Bu!", 1.9f);
        }

        IEnumerator Quarrel()
        {
            mother.gameObject.SetActive(false);
            son.gameObject.SetActive(true);
            motherShadow.gameObject.SetActive(true);
            // Hari sudah lebih gelap, dan yang terlihat hanya bayangan mereka.
            float daylight = sun.intensity;
            sun.intensity = daylight * 0.12f;
            bounce.enabled = false;
            shadowLamp.enabled = true;
            quarrel.Play();
            StartCoroutine(Ambience(0.35f, 1f));
            Shot("dinding");
            yield return Wait(4.2f);
            for (float t = 0; t < 1.1f; t += Time.deltaTime)
            {
                son.raise = Mathf.SmoothStep(0, 1, t / 0.7f);
                motherShadow.cower = Mathf.SmoothStep(0, 1, (t - 0.3f) / 0.8f);
                yield return null;
            }
            quarrel.Stop();
            yield return Wait(0.35f);
            Sound(slap);
            for (float t = 0; t < 0.13f; t += Time.deltaTime)
            {
                son.swing = t / 0.13f;
                yield return null;
            }
            // Pukulannya sendiri tidak diperlihatkan.
            screen.Black = 1f;
            ambience.volume = 0f;
            Sound(ringing, 0.55f);
            son.gameObject.SetActive(false);
            motherShadow.gameObject.SetActive(false);
            shadowLamp.enabled = false;
            bounce.enabled = floorLight.enabled = true;
            sun.intensity = daylight * 0.6f;
            yield return Wait(2.8f);
        }

        IEnumerator Fallen()
        {
            Shot("lantai");
            Vector3 from = photo.position;
            Quaternion tilt = photo.rotation;
            StartCoroutine(screen.Fade(0f, 0.5f));
            yield return Wait(0.45f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.42f)
            {
                photo.SetPositionAndRotation(new Vector3(Mathf.Lerp(from.x, photoFallen.position.x, t), Mathf.Lerp(from.y, photoFallen.position.y, t * t), Mathf.Lerp(from.z, photoFallen.position.z, t)),
                    Quaternion.Slerp(tilt, photoFallen.rotation, t));
                yield return null;
            }
            photo.SetPositionAndRotation(photoFallen.position, photoFallen.rotation);
            photoCrack.SetActive(true);
            Sound(glass);
            yield return Wait(1.3f);
            yield return screen.Say(null, "Tamparan itu keras. Kau tidak peduli.");
            yield return screen.Fade(1f, 0.5f);
        }

        IEnumerator Corridor()
        {
            roomSet.SetActive(false);
            corridorSet.SetActive(true);
            cabin.Open(0f);
            cabin.indicator.text = "4";
            footsteps.Play();
            StartCoroutine(Ambience(0.7f, 1.5f));
            Shot("lorong");
            yield return screen.Fade(0f, 0.8f);
            yield return Wait(0.6f);
            yield return screen.Say(null, "Kau hanya ingin keluar dari rumah ini sekarang juga.");
            Sound(bell, 0.7f);
            Sound(doors, 0.6f);
            yield return cabin.Slide(1f, 1.5f);
            yield return Wait(1.3f);
            footsteps.Stop();
            yield return screen.Fade(1f, 0.45f);
        }

        IEnumerator Lift()
        {
            Shot("tombol");
            hand.gameObject.SetActive(true);
            hand.SetPositionAndRotation(handAway.position, handAway.rotation);
            yield return screen.Fade(0f, 0.6f);
            yield return Reach(handAway, handPress, 0.7f);
            cabin.Press(true);
            Sound(button);
            yield return Wait(0.18f);
            yield return Reach(handPress, handAway, 0.6f);
            hand.gameObject.SetActive(false);
            Shot("lift");
            Sound(doors, 0.6f);
            yield return cabin.Slide(0f, 1.7f);
            StartCoroutine(cabin.Motor(1f, 1f));
            yield return Wait(0.8f);
            StartCoroutine(cabin.Travel(2.1f, "5", "6", "7"));
            Shot("angka");
            yield return Wait(1.4f);
            yield return screen.Say(null, "Tapi ini bukan jalan menuju kebebasan.");
            yield return Wait(0.5f);
            Sound(spark, 0.8f);
            yield return cabin.Flicker(1.6f, 0f);
            StartCoroutine(cabin.Motor(0f, 0.3f));
            yield return Wait(1.1f);
            // Bunyi "ting" dan pintunya terbuka di awal permainan.
            yield return screen.Fade(1f, 0.7f);
        }

        IEnumerator Reach(Transform from, Transform to, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / seconds);
                hand.SetPositionAndRotation(Vector3.Lerp(from.position, to.position, k), Quaternion.Slerp(from.rotation, to.rotation, k));
                yield return null;
            }
            hand.SetPositionAndRotation(to.position, to.rotation);
        }
    }
}
