namespace Cloudburst.Gameplay
{
    public static class WindFalloff
    {
        public static float Calculate(float distance, float radius)
        {
            if (radius <= 0f || distance >= radius)
            {
                return 0f;
            }

            if (distance <= 0f)
            {
                return 1f;
            }

            return 1f - (distance / radius);
        }
    }
}