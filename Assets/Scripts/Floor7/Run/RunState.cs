using System;

namespace SeventhFloor
{
    /// <summary>Aturan satu putaran: kunci, nyawa, koin, dan kapan putaran berakhir.</summary>
    public class RunState
    {
        public const int KeysNeeded = 3;
        public const int MaxLives = 3;
        public const float ImmunitySeconds = 3f;

        float immuneUntil = float.NegativeInfinity;

        public int Keys { get; private set; }
        public int Coins { get; private set; }
        public int Lives { get; private set; } = MaxLives;
        public bool IsOver { get; private set; }
        public bool LiftOpen => Keys >= KeysNeeded;

        public event Action<int> KeyTaken;
        public event Action<int> CoinTaken;
        public event Action<int> CoinUsed;
        public event Action<int> LifeLost;
        public event Action LiftOpened;
        public event Action Died;
        public event Action Finished;

        public void TakeKey()
        {
            if (IsOver || LiftOpen) return;
            Keys++;
            KeyTaken?.Invoke(Keys);
            if (LiftOpen) LiftOpened?.Invoke();
        }

        public void TakeCoin()
        {
            if (IsOver) return;
            Coins++;
            CoinTaken?.Invoke(Coins);
        }

        /// <returns>false jika tidak ada koin yang bisa dipakai.</returns>
        public bool UseCoin()
        {
            if (IsOver || Coins <= 0) return false;
            Coins--;
            CoinUsed?.Invoke(Coins);
            return true;
        }

        /// <returns>false jika pemain masih kebal atau putaran sudah berakhir.</returns>
        public bool LoseLife(float now)
        {
            if (IsOver || now < immuneUntil) return false;
            immuneUntil = now + ImmunitySeconds;
            Lives--;
            if (Lives <= 0) IsOver = true;
            LifeLost?.Invoke(Lives);
            if (Lives <= 0) Died?.Invoke();
            return true;
        }

        /// <returns>true hanya sekali, saat pemain berhasil kabur lewat lift.</returns>
        public bool TryFinish()
        {
            if (IsOver || !LiftOpen) return false;
            IsOver = true;
            Finished?.Invoke();
            return true;
        }
    }
}
