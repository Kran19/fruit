using System.Collections.Generic;
using FruitSlash.Core;
using UnityEngine;

namespace FruitSlash.Input
{
    public interface ISliceableTarget
    {
        int TargetId { get; }
        Vector2 WorldPosition { get; }
        float CollisionRadius { get; }
        bool CanBeSliced { get; }
    }

    /// <summary>
    /// Continuous segment-vs-circle collision detector with multi-fruit support and
    /// strict duplicate hit prevention across rapid swipes.
    /// </summary>
    public class SwipeCollisionDetector
    {
        // Tracks (targetId, strokeId) pairs already struck to prevent any double-callback scoring
        private readonly HashSet<long> _processedHits = new HashSet<long>();
        private int _lastStrokeId = -1;

        public void Reset()
        {
            _processedHits.Clear();
            _lastStrokeId = -1;
        }

        public void CollectHits<T>(
            Vector2 segStart,
            Vector2 segEnd,
            int strokeId,
            IReadOnlyList<T> candidates,
            List<T> results) where T : ISliceableTarget
        {
            results.Clear();
            if (candidates == null || candidates.Count == 0) return;

            if (strokeId != _lastStrokeId)
            {
                _processedHits.Clear();
                _lastStrokeId = strokeId;
            }

            for (int i = 0; i < candidates.Count; i++)
            {
                T target = candidates[i];
                if (target == null || !target.CanBeSliced) continue;

                long hitKey = MakeHitKey(target.TargetId, strokeId);
                if (_processedHits.Contains(hitKey)) continue;

                if (MathUtils.SegmentIntersectsCircle(segStart, segEnd, target.WorldPosition, target.CollisionRadius))
                {
                    _processedHits.Add(hitKey);
                    results.Add(target);
                }
            }
        }

        private static long MakeHitKey(int targetId, int strokeId)
        {
            return ((long)strokeId << 32) | (uint)targetId;
        }
    }
}
