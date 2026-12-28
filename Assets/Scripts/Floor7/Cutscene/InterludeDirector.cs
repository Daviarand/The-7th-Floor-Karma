using System.Collections;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Di dalam lift, sesudah putaran pertama dan kedua: turun, lega, lalu naik lagi ke lantai 7.</summary>
    public class InterludeDirector : CutsceneDirector
    {
        static readonly int CurseId = Shader.PropertyToID("_F7Curse"), CracksId = Shader.PropertyToID("_F7Cracks");

        public LiftCabin cabin;
        [Tooltip("Sosok yang menangis di sudut lift")] public Transform figure;
        [Tooltip("Letaknya tiap kali lampu menyala, makin dekat")] public Transform[] figureSteps;
        public AudioSource crying;
        public AudioClip bell, doors, spark, scare;

        /// <summary>Berapa kali sosok itu sudah terlihat.</summary>
        public int Sightings { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            figure.gameObject.SetActive(false);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Shader.SetGlobalFloat(CurseId, 0f);
            Shader.SetGlobalFloat(CracksId, 0f);
        }

        protected override IEnumerator Story()
        {
            // Loop sudah bertambah saat pemain masuk lift.
            bool second = RunSession.Loop >= 2;
            Shader.SetGlobalFloat(CurseId, second ? 0.45f : 0f);
            Shader.SetGlobalFloat(CracksId, second ? 0.55f : 0.2f);
            cabin.Open(1f);
            cabin.Press(true);
            cabin.indicator.text = "7";
            if (second) yield return Again(); else yield return Relief();
        }

        IEnumerator Relief()
        {
            Shot("pintu");
            yield return screen.Fade(0f, 0.7f);
            Sound(doors, 0.6f);
            yield return cabin.Slide(0f, 1.3f);
            StartCoroutine(cabin.Motor(1f, 0.8f));
            StartCoroutine(cabin.Travel(0.85f, "6", "5", "4", "3", "2"));
            yield return Wait(1f);
            Shot("angka");
            yield return Wait(0.5f);
            yield return screen.Say("Aku", "Turun... Akhirnya liftnya turun.", 2.2f);
            yield return Wait(0.9f);
            Sound(spark, 0.8f);
            StartCoroutine(cabin.Motor(0f, 0.2f));
            yield return cabin.Flicker(0.9f, 0.55f);
            yield return Wait(0.7f);
            StartCoroutine(cabin.Motor(1.2f, 0.6f));
            StartCoroutine(cabin.Travel(0.75f, "3", "4", "5", "6", "7"));
            yield return screen.Say(null, "Kamu pikir kamu sudah menemukan jalan keluar?");
            yield return screen.Say(null, "Tidak semudah itu...", 1.8f);
            Sound(spark, 0.8f);
            StartCoroutine(cabin.Motor(0f, 0.3f));
            yield return cabin.Flicker(0.8f, 0f);
            yield return Wait(0.5f);
        }

        IEnumerator Again()
        {
            cabin.Lamp = 0.8f;
            Shot("sudut");
            yield return screen.Fade(0f, 0.7f);
            Sound(doors, 0.6f);
            yield return cabin.Slide(0f, 1.3f);
            StartCoroutine(cabin.Motor(1f, 0.8f));
            StartCoroutine(cabin.Travel(1.5f, "6", "5", "6", "7", "7"));
            crying.Play();
            yield return Wait(0.8f);
            var words = StartCoroutine(Words());
            for (int i = 0; i < figureSteps.Length; i++)
            {
                // Sosoknya hanya berpindah selama lampu benar-benar mati.
                Sound(spark, 0.7f);
                yield return cabin.Flicker(0.5f, 0f);
                figure.gameObject.SetActive(true);
                figure.SetPositionAndRotation(figureSteps[i].position, figureSteps[i].rotation);
                yield return Wait(0.45f);
                cabin.Lamp = 0.75f;
                Sightings++;
                yield return Wait(i == figureSteps.Length - 1 ? 1.1f : 2.1f);
            }
            yield return words;
            Sound(scare, 0.8f);
            cabin.Lamp = 0f;
            crying.Stop();
            StartCoroutine(cabin.Motor(0f, 0.1f));
            screen.Black = 1f;
            yield return Wait(1f);
        }

        IEnumerator Words()
        {
            yield return screen.Say(null, "Ingatlah kembali rasa sakit yang kau berikan pada orang tuamu.");
            yield return Wait(0.3f);
            yield return screen.Say(null, "Hukumanmu bukanlah kematian, melainkan pengulangan.");
        }
    }
}
