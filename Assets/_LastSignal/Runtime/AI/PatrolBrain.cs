using System;

namespace LastSignal
{
    public enum PatrolState
    {
        Patrol,
        /// <summary>Noticed something; moves to the last known position and looks around.</summary>
        Investigate,
        /// <summary>Confirmed the player; chases for a limited time within its leash.</summary>
        Pursue,
        /// <summary>Gives up and walks home. Ignores the player until home.</summary>
        Return,
    }

    [Serializable]
    public sealed class PatrolTuning
    {
        [UnityEngine.Tooltip("Seconds the player must stay noticed before an investigation becomes a pursuit.")]
        public float confirmSeconds = 1.2f;
        public float investigateSeconds = 4f;
        [UnityEngine.Tooltip("Hard cap on any pursuit, so it can never pin the player indefinitely.")]
        public float maxPursueSeconds = 6f;
        [UnityEngine.Tooltip("Seconds without sight before a pursuit is abandoned.")]
        public float loseSightSeconds = 1.5f;
        [UnityEngine.Tooltip("Distance from home beyond which the agent always gives up.")]
        public float leashRadius = 16f;
        public float arriveDistance = 1.2f;
    }

    public readonly struct PatrolSenses
    {
        public readonly bool PlayerNoticed;
        public readonly float DistanceFromHome;
        public readonly bool AtDestination;
        public readonly bool ContactedPlayer;

        public PatrolSenses(bool noticed, float distanceFromHome, bool atDestination, bool contacted)
        {
            PlayerNoticed = noticed;
            DistanceFromHome = distanceFromHome;
            AtDestination = atDestination;
            ContactedPlayer = contacted;
        }
    }

    /// <summary>
    /// Replaceable behaviour model for the placeholder patrol agent. It decides state only; movement and sensing are
    /// done by <see cref="PatrolAgent"/>. Every pursuit ends by timeout, leash, lost sight, or contact, so the agent
    /// cannot block progression indefinitely.
    /// </summary>
    public sealed class PatrolBrain
    {
        readonly PatrolTuning tuning;
        float stateTime;
        float noticedTime;
        float unseenTime;

        public PatrolState State { get; private set; } = PatrolState.Patrol;
        public string LastTransitionReason { get; private set; } = "start";

        public event Action<PatrolState, PatrolState, string> Transitioned;

        public PatrolBrain(PatrolTuning tuning)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        public void Reset()
        {
            stateTime = noticedTime = unseenTime = 0f;
            State = PatrolState.Patrol;
            LastTransitionReason = "reset";
        }

        public void Tick(float deltaTime, in PatrolSenses senses)
        {
            stateTime += deltaTime;
            switch (State)
            {
                case PatrolState.Patrol:
                    if (senses.PlayerNoticed) Go(PatrolState.Investigate, "noticed player");
                    break;

                case PatrolState.Investigate:
                    noticedTime = senses.PlayerNoticed ? noticedTime + deltaTime : 0f;
                    if (noticedTime >= tuning.confirmSeconds) Go(PatrolState.Pursue, "confirmed player");
                    else if (senses.DistanceFromHome > tuning.leashRadius) Go(PatrolState.Return, "left territory");
                    else if (stateTime >= tuning.investigateSeconds && !senses.PlayerNoticed) Go(PatrolState.Return, "found nothing");
                    break;

                case PatrolState.Pursue:
                    unseenTime = senses.PlayerNoticed ? 0f : unseenTime + deltaTime;
                    if (senses.ContactedPlayer) Go(PatrolState.Return, "made contact");
                    else if (senses.DistanceFromHome > tuning.leashRadius) Go(PatrolState.Return, "leash limit");
                    else if (unseenTime >= tuning.loseSightSeconds) Go(PatrolState.Return, "lost sight");
                    else if (stateTime >= tuning.maxPursueSeconds) Go(PatrolState.Return, "pursuit timed out");
                    break;

                case PatrolState.Return:
                    if (senses.AtDestination || senses.DistanceFromHome <= tuning.arriveDistance) Go(PatrolState.Patrol, "back home");
                    break;
            }
        }

        void Go(PatrolState next, string reason)
        {
            var previous = State;
            State = next;
            LastTransitionReason = reason;
            stateTime = noticedTime = unseenTime = 0f;
            Transitioned?.Invoke(previous, next, reason);
        }
    }
}
