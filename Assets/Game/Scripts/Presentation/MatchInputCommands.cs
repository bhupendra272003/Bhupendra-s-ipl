using System;
using UnityEngine;

namespace IPLLegends.Presentation
{
    public enum BattingShotType { Defensive, Ground, Loft }
    public enum ShotDirection { ThirdMan, Point, Cover, Straight, MidOn, MidWicket, SquareLeg, FineLeg }
    public enum BowlingDeliveryType { Fast, Swing, Seam, OffSpin, LegSpin }

    public sealed class BattingShotCommand
    {
        public BattingShotType ShotType { get; }
        public ShotDirection Direction { get; }
        public float InputTime { get; }

        public BattingShotCommand(BattingShotType shotType, ShotDirection direction, float inputTime)
        {
            ShotType = shotType;
            Direction = direction;
            InputTime = inputTime;
        }
    }

    public sealed class BowlingDeliveryCommand
    {
        public BowlingDeliveryType DeliveryType { get; }
        public float Line01 { get; }
        public float Length01 { get; }
        public float Power01 { get; }
        public float ReleaseTime { get; }

        public BowlingDeliveryCommand(BowlingDeliveryType deliveryType, float line01, float length01, float power01, float releaseTime)
        {
            DeliveryType = deliveryType;
            Line01 = Mathf.Clamp(line01, -1f, 1f);
            Length01 = Mathf.Clamp01(length01);
            Power01 = Mathf.Clamp01(power01);
            ReleaseTime = releaseTime;
        }
    }

    public static class ShotDirectionClassifier
    {
        // Screen-space swipe mapping: right=point, upper-right=cover, up=straight,
        // upper-left=mid-on, left=mid-wicket, lower-left=square-leg,
        // down=fine-leg, lower-right=third-man.
        private static readonly ShotDirection[] Directions =
        {
            ShotDirection.Point, ShotDirection.Cover, ShotDirection.Straight,
            ShotDirection.MidOn, ShotDirection.MidWicket, ShotDirection.SquareLeg,
            ShotDirection.FineLeg, ShotDirection.ThirdMan
        };

        public static ShotDirection Classify(Vector2 swipe, float minimumDistance = 35f)
        {
            if (swipe.sqrMagnitude < minimumDistance * minimumDistance)
                return ShotDirection.Straight;

            var angle = Mathf.Atan2(swipe.y, swipe.x) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            var sector = Mathf.RoundToInt(angle / 45f) % 8;
            return Directions[sector];
        }
    }
}
