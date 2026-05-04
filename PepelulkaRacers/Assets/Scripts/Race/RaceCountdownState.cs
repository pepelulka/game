using System;

namespace PepelulkaRacers.Race
{
    public sealed class RaceCountdownState
    {
        private readonly float _startSeconds;
        private readonly float _goDuration;
        private float _elapsedTime;

        public RaceCountdownState(float startSeconds, float goDuration)
        {
            if (startSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(startSeconds), "Start seconds cannot be negative.");
            }

            if (goDuration < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(goDuration), "GO duration cannot be negative.");
            }

            _startSeconds = startSeconds;
            _goDuration = goDuration;
            _elapsedTime = 0f;
        }

        public string DisplayText
        {
            get
            {
                if (IsFinished)
                {
                    return string.Empty;
                }

                if (_elapsedTime < _startSeconds)
                {
                    float remaining = _startSeconds - _elapsedTime;
                    int wholeSeconds = (int)Math.Ceiling(remaining);
                    if (wholeSeconds < 1)
                    {
                        wholeSeconds = 1;
                    }

                    return wholeSeconds.ToString();
                }

                return "GO";
            }
        }

        public bool IsFinished
        {
            get { return _elapsedTime >= _startSeconds + _goDuration; }
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || IsFinished)
            {
                return;
            }

            _elapsedTime += deltaTime;
            float totalDuration = _startSeconds + _goDuration;
            if (_elapsedTime > totalDuration)
            {
                _elapsedTime = totalDuration;
            }
        }
    }
}
