using Microsoft.Maui.Handlers;
#if MACCATALYST
using PlaceholderView = UIKit.UIView;
#else
using PlaceholderView = Microsoft.UI.Xaml.Controls.Grid;
#endif

namespace Lottie.Maui.Platforms.Unsupported
{
    /// <summary>
    /// The handler for platforms that Lottie does not support yet (Mac Catalyst and Windows): it shows an empty view of the
    /// requested size, so pages that use <see cref="AnimationView"/> still build and run there.
    /// Setting an animation raises <see cref="AnimationView.OnFailure"/> once with a <see cref="PlatformNotSupportedException"/>.
    /// </summary>
    public partial class AnimationViewHandler : ViewHandler<AnimationView, PlaceholderView>
    {
        private int _reportedAnimationVersion = -1;

        /// <summary>The property mapper.</summary>
        public static readonly PropertyMapper<AnimationView, AnimationViewHandler> PropertyMapper = new(ViewHandler.ViewMapper)
        {
            [nameof(AnimationView.Animation)] = MapAnimation,
            [nameof(AnimationView.AnimationSource)] = MapAnimation,
        };

        /// <summary>Creates the handler with the default <see cref="PropertyMapper"/>.</summary>
        public AnimationViewHandler() : base(PropertyMapper)
        {
        }

        /// <summary>Creates the handler with a custom mapper.</summary>
        public AnimationViewHandler(IPropertyMapper mapper) : base(mapper ?? PropertyMapper)
        {
        }

        /// <inheritdoc />
        protected override PlaceholderView CreatePlatformView() => new();

        /// <inheritdoc />
        protected override void DisconnectHandler(PlaceholderView platformView)
        {
            _reportedAnimationVersion = -1;
            base.DisconnectHandler(platformView);
        }

        /// <summary>Reports once per animation that this platform cannot play it.</summary>
        public static void MapAnimation(AnimationViewHandler handler, AnimationView view)
        {
            if (view.Animation is null || view.IsUpdatingAnimation || handler._reportedAnimationVersion == view.AnimationVersion)
                return;

            handler._reportedAnimationVersion = view.AnimationVersion;
            view.InvokeFailure(new PlatformNotSupportedException(
                "Lottie animations play on Android and iOS. This platform shows an empty placeholder instead."));
        }
    }
}
