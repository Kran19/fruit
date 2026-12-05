using FruitSlash.Core;
using UnityEngine;

namespace FruitSlash.Data
{
    [CreateAssetMenu(fileName = "BladeDefinition", menuName = "Fruit Slash/Blade Definition")]
    public class BladeDefinitionSO : ScriptableObject
    {
        public string Id = "classic_cyber";
        public string DisplayName = "Cyber Frost";
        public string Description = "Classic white-blue energy slash with crisp plasma sparks.";
        public int Cost = 0;
        public bool UnlockedByDefault = true;
        public Rarity Rarity = Rarity.Common;

        [Header("Trail Visuals")]
        public Color HeadColor = new Color(0.92f, 0.99f, 1f, 1f);
        public Color MidColor = new Color(0.22f, 0.85f, 1f, 0.95f);
        public Color TailColor = new Color(0.08f, 0.36f, 0.95f, 0f);
        public float TrailWidth = 0.28f;
        public float TrailLifetime = 0.20f;

        [Header("Particles & Audio")]
        public BladeParticleStyle ParticleStyle = BladeParticleStyle.Sparks;
        public Color ParticleColor = new Color(0.55f, 0.95f, 1f, 1f);
        public float WhooshPitchOffset = 0f;
        public float SlicePitchOffset = 0f;
    }
}
