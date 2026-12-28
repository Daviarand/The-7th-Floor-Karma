using System.Collections;
using TMPro;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Kabin lift di cutscene: pintu, angka lantai, tombol, dan lampunya.</summary>
    public class LiftCabin : MonoBehaviour
    {
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public Transform leftDoor, rightDoor;
        [Tooltip("Sampai tepi daunnya masuk ke dalam kusen; bila persis rata, keduanya berkedip")] public float slideDistance = 0.56f;
        public TMP_Text indicator;
        public Renderer groundButton;
        public Material litButton;
        public Light lamp;
        [Tooltip("Pendar angka dan tombol, tetap menyala saat lampunya mati")] public Light panelGlow;
        public Renderer lampGlass;
        public AudioSource motor;

        Vector3 left, right;
        float lampPower, motorVolume, level = 1f;
        Color glass;
        MaterialPropertyBlock block;
        Material darkButton;

        /// <summary>0 tertutup, 1 terbuka.</summary>
        public float Opening { get; private set; }

        /// <summary>Terang lampu kabin: 0 mati, 1 normal.</summary>
        public float Lamp
        {
            get => level;
            set
            {
                level = value;
                lamp.intensity = lampPower * value;
                block.SetColor(EmissionColor, glass * value);
                lampGlass.SetPropertyBlock(block);
            }
        }

        void Awake()
        {
            left = leftDoor.localPosition;
            right = rightDoor.localPosition;
            lampPower = lamp.intensity;
            motorVolume = motor.volume;
            motor.volume = 0f;
            glass = lampGlass.sharedMaterial.GetColor(EmissionColor);
            darkButton = groundButton.sharedMaterials[groundButton.sharedMaterials.Length - 1];
            block = new MaterialPropertyBlock();
        }

        public void Press(bool on)
        {
            // Bahan terakhir adalah tutup tombolnya; yang pertama cincin logam.
            var all = groundButton.sharedMaterials;
            all[all.Length - 1] = on ? litButton : darkButton;
            groundButton.sharedMaterials = all;
        }

        public void Open(float amount)
        {
            Opening = Mathf.Clamp01(amount);
            leftDoor.localPosition = left + Vector3.left * (slideDistance * Opening);
            rightDoor.localPosition = right + Vector3.right * (slideDistance * Opening);
        }

        public IEnumerator Slide(float to, float seconds)
        {
            float from = Opening;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                Open(Mathf.SmoothStep(from, to, t / seconds));
                yield return null;
            }
            Open(to);
        }

        /// <summary>Angkanya berganti satu per satu, dengan kabin yang sedikit bergetar.</summary>
        public IEnumerator Travel(float secondsEach, params string[] floors)
        {
            foreach (var f in floors)
            {
                yield return new WaitForSeconds(secondsEach);
                indicator.text = f;
            }
        }

        public IEnumerator Motor(float to, float seconds)
        {
            if (!motor.isPlaying) motor.Play();
            float from = motor.volume;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                motor.volume = Mathf.Lerp(from, to * motorVolume, t / seconds);
                yield return null;
            }
            motor.volume = to * motorVolume;
        }

        /// <summary>Lampu berkedip lalu berhenti di terang yang diminta.</summary>
        public IEnumerator Flicker(float seconds, float end)
        {
            for (float t = 0; t < seconds;)
            {
                Lamp = Random.value < 0.45f ? Random.Range(0f, 0.12f) : Random.Range(0.4f, 1.1f);
                float wait = Random.Range(0.04f, 0.13f);
                t += wait;
                yield return new WaitForSeconds(wait);
            }
            Lamp = end;
        }
    }
}
