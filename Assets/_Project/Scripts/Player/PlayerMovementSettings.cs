using UnityEngine;

namespace ProjectHorizon.Player
{
    /// <summary>
    /// Sammelt alle Bewegungswerte der Spielfigur in einem Daten-Asset.
    /// Änderungen im Play Mode bleiben erhalten, so lassen sich Werte direkt beim Spielen ausprobieren.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerMovementSettings", menuName = "Project Horizon/Player Movement Settings")]
    public class PlayerMovementSettings : ScriptableObject
    {
        [Header("Laufen und Rennen")]
        [Tooltip("Geschwindigkeit beim normalen Laufen in Metern pro Sekunde.")]
        [SerializeField, Range(0.5f, 10f)] private float walkSpeed = 4f;

        [Tooltip("Geschwindigkeit beim Rennen (Shift gedrückt) in Metern pro Sekunde.")]
        [SerializeField, Range(1f, 20f)] private float sprintSpeed = 7.5f;

        [Tooltip("Wie schnell die Figur auf Zielgeschwindigkeit beschleunigt (m/s²).")]
        [SerializeField, Range(1f, 100f)] private float acceleration = 25f;

        [Tooltip("Wie schnell die Figur ohne Eingabe abbremst (m/s²).")]
        [SerializeField, Range(1f, 100f)] private float deceleration = 30f;

        [Tooltip("Anteil der Beschleunigung, der in der Luft noch wirkt (0 = keine Steuerung, 1 = wie am Boden).")]
        [SerializeField, Range(0f, 1f)] private float airControl = 0.4f;

        [Tooltip("Wie schnell sich die Figur in Laufrichtung dreht (Grad pro Sekunde).")]
        [SerializeField, Range(90f, 1440f)] private float turnSpeed = 720f;

        [Header("Springen")]
        [Tooltip("Sprunghöhe in Metern.")]
        [SerializeField, Range(0.2f, 5f)] private float jumpHeight = 1.4f;

        [Tooltip("Zeit nach dem Verlassen einer Kante, in der ein Sprung noch zählt (Sekunden).")]
        [SerializeField, Range(0f, 0.5f)] private float coyoteTime = 0.15f;

        [Tooltip("Zeit, die ein zu früh gedrückter Sprung vor der Landung gespeichert wird (Sekunden).")]
        [SerializeField, Range(0f, 0.5f)] private float jumpBufferTime = 0.15f;

        [Header("Schwerkraft")]
        [Tooltip("Schwerkraft in m/s² (negativ = nach unten). Die echte Erde hat -9,81, Spiele nutzen oft mehr.")]
        [SerializeField, Range(-60f, -1f)] private float gravity = -20f;

        [Tooltip("Höchste Fallgeschwindigkeit in m/s (negativ).")]
        [SerializeField, Range(-100f, -5f)] private float maxFallSpeed = -40f;

        [Tooltip("Kleine Abwärtsgeschwindigkeit am Boden, damit die Figur auf Rampen nicht abhebt.")]
        [SerializeField, Range(-10f, -0.1f)] private float groundedStickVelocity = -2f;

        public float WalkSpeed => walkSpeed;
        public float SprintSpeed => sprintSpeed;
        public float Acceleration => acceleration;
        public float Deceleration => deceleration;
        public float AirControl => airControl;
        public float TurnSpeed => turnSpeed;
        public float JumpHeight => jumpHeight;
        public float CoyoteTime => coyoteTime;
        public float JumpBufferTime => jumpBufferTime;
        public float Gravity => gravity;
        public float MaxFallSpeed => maxFallSpeed;
        public float GroundedStickVelocity => groundedStickVelocity;
    }
}
