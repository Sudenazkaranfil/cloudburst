using System;

namespace Cloudburst.Core
{
    public sealed class BoothTiming
    {
        private readonly float _attractDelay;
        private readonly float _idleTimeout;
        private readonly float _gameOverTimeout;
        private float _readyElapsed;
        private float _playingIdleElapsed;
        private float _gameOverElapsed;

        public BoothTiming(float attractDelay, float idleTimeout, float gameOverTimeout)
        {
            _attractDelay = Math.Max(attractDelay, 0f);
            _idleTimeout = Math.Max(idleTimeout, 0f);
            _gameOverTimeout = Math.Max(gameOverTimeout, 0f);
        }

        public bool AdvanceReady(float deltaTime, bool hasPointerInput)
        {
            _readyElapsed = hasPointerInput
                ? 0f
                : _readyElapsed + Math.Max(deltaTime, 0f);
            return _readyElapsed >= _attractDelay;
        }

        public bool AdvancePlaying(float deltaTime, bool hasPointerInput)
        {
            _playingIdleElapsed = hasPointerInput
                ? 0f
                : _playingIdleElapsed + Math.Max(deltaTime, 0f);
            return _playingIdleElapsed >= _idleTimeout;
        }

        public bool AdvanceGameOver(float deltaTime)
        {
            _gameOverElapsed += Math.Max(deltaTime, 0f);
            return _gameOverElapsed >= _gameOverTimeout;
        }

        public void ResetReady()
        {
            _readyElapsed = 0f;
        }

        public void ResetPlaying()
        {
            _playingIdleElapsed = 0f;
        }

        public void ResetGameOver()
        {
            _gameOverElapsed = 0f;
        }
    }
}