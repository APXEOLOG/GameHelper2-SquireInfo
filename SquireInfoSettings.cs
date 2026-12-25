namespace SquireInfo
{
    using GameHelper.Plugin;

    /// <summary><see cref="SquireInfoCore" /> settings.</summary>
    public sealed class SquireInfoSettings : IPSettings
    {
        /// <summary>Show the small window.</summary>
        public bool ShowCompact = true;

        /// <summary>Show the window with every buff and stat.</summary>
        public bool ShowDetails = false;

        /// <summary>Clicks go through the small window to the game, and it can't be moved.</summary>
        public bool Locked = false;

        /// <summary>Also show the small window in towns and hideouts.</summary>
        public bool ShowInTown = true;

        /// <summary>List the basic attack among the skills in the small window.</summary>
        public bool ShowBasicAttack = false;

        /// <summary>Say in the small window whether the Squire is linked.</summary>
        public bool ShowLink = true;

        /// <summary>Show icons in the small window.</summary>
        public bool ShowIcons = true;

        /// <summary>Background opacity of the small window.</summary>
        public float Opacity = 0.75f;
    }
}
