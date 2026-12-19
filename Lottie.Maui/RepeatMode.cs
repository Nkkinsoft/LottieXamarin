namespace Lottie.Maui
{
    /// <summary>What the animation does when it reaches the end and has repeats left (see <see cref="AnimationView.RepeatCount"/>).</summary>
    public enum RepeatMode
    {
        /// <summary>Each repeat starts again from the beginning.</summary>
        Restart = 0,

        /// <summary>Each repeat plays in the other direction (forwards, backwards, forwards…).</summary>
        Reverse = 1,

        /// <summary>
        /// Repeat the animation forever from the beginning. Kept for compatibility: it mixed a direction with a count.
        /// Use <see cref="Restart"/> with <see cref="AnimationView.RepeatCount"/> = <see cref="AnimationView.RepeatForever"/> instead.
        /// </summary>
        [Obsolete("Use RepeatMode.Restart (or Reverse) with RepeatCount = AnimationView.RepeatForever (-1).")]
        Infinite = 2
    }

    /// <summary>
    /// The repeat settings both platforms apply, worked out once from <see cref="AnimationView.RepeatMode"/> and
    /// <see cref="AnimationView.RepeatCount"/> so Android and iOS behave the same.
    /// </summary>
    /// <param name="Reverse">True when every other play runs backwards.</param>
    /// <param name="Count">Extra plays after the first one; <see cref="AnimationView.RepeatForever"/> (-1) for no end.</param>
    internal readonly record struct RepeatPlan(bool Reverse, int Count)
    {
        /// <summary>True when the animation never stops by itself.</summary>
        public bool IsForever => Count < 0;

        /// <summary>
        /// <see cref="RepeatMode.Infinite"/> means "restart forever"; any negative count means forever, on both platforms.
        /// </summary>
        public static RepeatPlan From(RepeatMode mode, int count)
        {
#pragma warning disable CS0618 // the obsolete value is still accepted and mapped here, in one place
            if (mode == RepeatMode.Infinite)
                return new RepeatPlan(false, AnimationView.RepeatForever);
#pragma warning restore CS0618
            return new RepeatPlan(mode == RepeatMode.Reverse, count < 0 ? AnimationView.RepeatForever : count);
        }
    }
}
