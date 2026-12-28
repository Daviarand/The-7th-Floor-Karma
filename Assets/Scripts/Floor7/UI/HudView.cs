using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SeventhFloor
{
    /// <summary>Tampilan nyawa, koin, kunci, dan senter. Hanya menampilkan; angkanya milik RunState.</summary>
    public class HudView : MonoBehaviour
    {
        [Header("Nyawa")]
        public Image[] candles;
        public Sprite candleLit, candleOut;

        [Header("Kunci dan koin")]
        public Image[] keys;
        public Graphic coinIcon;
        public TMP_Text coinText;

        [Header("Senter")]
        public Graphic torchIcon;
        public TMP_Text torchText;
        public Image torchFill;

        [Header("Warna")]
        public Color normal = new Color(0.9f, 0.87f, 0.81f, 0.92f);
        public Color faint = new Color(0.9f, 0.87f, 0.81f, 0.3f);
        public Color warning = new Color(0.85f, 0.2f, 0.15f, 1f);
        public Color gold = new Color(0.95f, 0.76f, 0.38f, 1f);

        // Ikon yang baru berubah membesar sesaat supaya perubahannya tertangkap mata.
        Transform punched;
        float punch;

        /// <param name="most">Jumlah nyawa di awal; lilin sisanya disembunyikan.</param>
        public void SetLives(int lives, int most = 3)
        {
            for (int i = 0; i < candles.Length; i++)
            {
                candles[i].enabled = i < most;
                bool lit = i < lives;
                if (candles[i].sprite == candleLit && !lit) Punch(candles[i].transform);
                candles[i].sprite = lit ? candleLit : candleOut;
                candles[i].color = !lit ? faint : lives == 1 ? warning : normal;
            }
        }

        public void SetKeys(int count)
        {
            for (int i = 0; i < keys.Length; i++) keys[i].color = i < count ? gold : faint;
            if (count > 0 && count <= keys.Length) Punch(keys[count - 1].transform);
        }

        public void SetCoins(int coins)
        {
            if (coinText.text != "" && coinText.text != coins.ToString()) Punch(coinIcon.transform);
            coinText.text = coins.ToString();
            coinIcon.color = coins > 0 ? gold : faint;
            coinText.color = coins > 0 ? normal : faint;
        }

        public void SetTorch(int percent, bool low, bool on)
        {
            torchText.text = $"{percent}%";
            torchFill.fillAmount = percent / 100f;
            var c = low ? warning : normal;
            if (!on) c.a *= 0.6f;
            torchIcon.color = torchText.color = torchFill.color = c;
        }

        void Punch(Transform t)
        {
            if (punched != null) punched.localScale = Vector3.one;
            punched = t;
            punch = 1f;
        }

        void Update()
        {
            if (punched == null) return;
            punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 2.5f);
            punched.localScale = Vector3.one * (1f + 0.5f * punch * punch);
            if (punch <= 0f) punched = null;
        }
    }
}
