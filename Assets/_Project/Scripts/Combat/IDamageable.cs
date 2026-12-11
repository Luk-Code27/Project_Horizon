using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Alles, was Schaden nehmen kann (Testgegner, später Gegner, Kisten usw.).
    /// </summary>
    public interface IDamageable
    {
        /// <summary>True, solange das Ziel noch getroffen werden kann.</summary>
        bool CanTakeDamage { get; }

        /// <param name="amount">Schaden in Lebenspunkten.</param>
        /// <param name="sourcePosition">Von wo der Treffer kam (z. B. Position des Spielers).</param>
        void TakeDamage(float amount, Vector3 sourcePosition);
    }
}
