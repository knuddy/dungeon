using System;

namespace dungeon.Util;

public class GaussianRandom
{
    private readonly Random rng;
    private double? next;
    private readonly int minimum;
    private readonly int maximum;
    private readonly double mean;
    private readonly double stdDev;

    public GaussianRandom(Random rng, int minimum, int maximum)
    {
        this.rng = rng;

        this.minimum = minimum;
        this.maximum = maximum;

        mean = (maximum + minimum) / 2.0;
        stdDev = (maximum - mean) / 3;

        if (stdDev <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stdDev), "Standard deviation must be positive.");
        }
    }

    public int Next()
    {
        return (int)Math.Round(Math.Clamp(nextDouble(), minimum, maximum));
    }

    /// <summary>
    /// Generates a normally distributed random number (Gaussian).
    /// </summary>
    /// <returns>A random double from the normal distribution.</returns>
    private double nextDouble()
    {
        // If we have a cached value from the last calculation, return it
        if (next.HasValue)
        {
            double result = next.Value;
            next = null; // Clear the cache
            return result * stdDev + mean;
        }

        // Box-Muller Transform requires two uniform random numbers
        double u1, u2, s;
        do
        {
            // u1 and u2 are uniformly distributed in [-1, 1]
            u1 = 2.0 * rng.NextDouble() - 1.0;
            u2 = 2.0 * rng.NextDouble() - 1.0;
            s = u1 * u1 + u2 * u2;
        }
        // Reject if the point (u1, u2) is outside the unit circle or at the origin
        while (s is >= 1.0 or 0.0);

        // Apply the transformation to get two standard normal deviates (mean=0, stdDev=1)
        double magnitude = Math.Sqrt(-2.0 * Math.Log(s) / s);

        // Store the second value for the next call
        next = u2 * magnitude;

        // Return the first value, scaled and translated
        return (u1 * magnitude) * stdDev + mean;
    }
}