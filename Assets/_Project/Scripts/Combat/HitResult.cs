namespace ProjectHorizon.Combat
{
    /// <summary>Was ein Angriff auf den Spieler bewirkt hat.</summary>
    public enum HitResult
    {
        /// <summary>Kein Treffer (unverwundbar, bewusstlos oder außer Reichweite).</summary>
        Ignored,

        /// <summary>Rechtzeitig geblockt: kein Schaden, der Angreifer taumelt.</summary>
        Parried,

        /// <summary>Geblockt: stark verringerter Schaden.</summary>
        Blocked,

        /// <summary>Voller Treffer.</summary>
        Hit,
    }
}
