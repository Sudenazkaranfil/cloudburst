using System;

namespace Cloudburst.Gameplay
{
    public sealed class ReactionStats
    {
        private int _count;
        private int _hits;
        private long _totalReactionMilliseconds;
        private int _bestReactionMilliseconds;

        public int Count => _count;
        public int Hits => _hits;
        public int AverageReactionMilliseconds => _hits == 0
            ? 0
            : (int)Math.Round(_totalReactionMilliseconds / (double)_hits, MidpointRounding.AwayFromZero);
        public int BestReactionMilliseconds => _hits == 0 ? 0 : _bestReactionMilliseconds;

        public void RegisterTarget()
        {
            if (_count < int.MaxValue)
            {
                _count++;
            }
        }

        public bool RecordHit(float reactionSeconds)
        {
            if (_hits >= _count)
            {
                return false;
            }

            int reactionMilliseconds = LightningTargetRules.ToReactionMilliseconds(reactionSeconds);
            _hits++;
            _totalReactionMilliseconds += reactionMilliseconds;
            if (_hits == 1 || reactionMilliseconds < _bestReactionMilliseconds)
            {
                _bestReactionMilliseconds = reactionMilliseconds;
            }

            return true;
        }

        public void Reset()
        {
            _count = 0;
            _hits = 0;
            _totalReactionMilliseconds = 0;
            _bestReactionMilliseconds = 0;
        }
    }
}