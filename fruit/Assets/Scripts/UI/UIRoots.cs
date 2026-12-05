using UnityEngine;

namespace FruitSlash.UI
{
    /// <summary>Canvas layers shared by every view, back to front.</summary>
    public class UIRoots
    {
        /// <summary>Full-screen hub backgrounds and menu decorations.</summary>
        public RectTransform Background;
        /// <summary>Safe-area screen content (menus, HUD, bottom nav).</summary>
        public RectTransform Safe;
        /// <summary>Full-screen floating score/combo popups and edge glows.</summary>
        public RectTransform Popups;
        /// <summary>Full-screen modal backdrops (blur, dim).</summary>
        public RectTransform Overlay;
        /// <summary>Safe-area modal content (pause, settings, results).</summary>
        public RectTransform OverlaySafe;
        /// <summary>Full-screen UI particles (always on top of modals).</summary>
        public RectTransform FX;

        public HubBackground Hub;
        public BlurBackdrop Blur;
    }
}
