using System;
using UnityEngine;

namespace SeventhFloor
{
    public enum AngelState { Patrol, Investigate, Chase, Search, Rage }

    /// <summary>
    /// Keputusan Angel tanpa urusan scene. Ia hanya tahu posisi pemain saat melihatnya,
    /// kecuali saat mengamuk.
    /// </summary>
    public class AngelBrain
    {
        /// <summary>Lama mencari paling sebentar dan paling lama (detik).</summary>
        public Vector2 Search { get; set; } = new Vector2(6f, 10f);

        readonly Func<Vector3> nextPatrolPoint;
        readonly Func<Vector3, Vector3> searchPointNear;
        Vector3 searchCenter;
        float searchUntil;
        bool hasDestination, seesPlayer;

        public AngelState State { get; private set; } = AngelState.Patrol;
        public Vector3 Destination { get; private set; }
        public float LastSeenTime { get; private set; } = float.NegativeInfinity;

        public event Action<AngelState> Changed;

        public AngelBrain(Func<Vector3> nextPatrolPoint, Func<Vector3, Vector3> searchPointNear)
        {
            this.nextPatrolPoint = nextPatrolPoint;
            this.searchPointNear = searchPointNear;
        }

        public void Tick(float now, bool sees, Vector3 playerPosition, bool arrived)
        {
            seesPlayer = sees;
            if (sees) LastSeenTime = now;

            if (State == AngelState.Rage)
            {
                GoTo(playerPosition);
                return;
            }
            if (sees)
            {
                GoTo(playerPosition);
                Change(AngelState.Chase);
                return;
            }

            switch (State)
            {
                case AngelState.Patrol:
                    if (!hasDestination || arrived) GoTo(nextPatrolPoint());
                    break;
                case AngelState.Chase:
                case AngelState.Investigate:
                    if (arrived) StartSearch(now);
                    break;
                case AngelState.Search:
                    if (now >= searchUntil)
                    {
                        GoTo(nextPatrolPoint());
                        Change(AngelState.Patrol);
                    }
                    else if (arrived) GoTo(searchPointNear(searchCenter));
                    break;
            }
        }

        public void Hear(Vector3 position, float now)
        {
            if (State == AngelState.Rage || seesPlayer) return;
            GoTo(position);
            Change(AngelState.Investigate);
        }

        public void EnterRage() => Change(AngelState.Rage);

        /// <summary>Melupakan pemain. Amukan tidak bisa dibatalkan.</summary>
        public void Reset()
        {
            LastSeenTime = float.NegativeInfinity;
            seesPlayer = hasDestination = false;
            if (State != AngelState.Rage) Change(AngelState.Patrol);
        }

        void StartSearch(float now)
        {
            searchCenter = Destination;
            searchUntil = now + UnityEngine.Random.Range(Search.x, Search.y);
            GoTo(searchPointNear(searchCenter));
            Change(AngelState.Search);
        }

        void GoTo(Vector3 point)
        {
            Destination = point;
            hasDestination = true;
        }

        void Change(AngelState next)
        {
            if (State == next) return;
            State = next;
            Changed?.Invoke(next);
        }
    }
}
