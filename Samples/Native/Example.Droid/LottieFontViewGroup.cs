using Android.Content;
using Android.Util;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;
using Com.Airbnb.Lottie;

namespace LottieSamples.Droid
{
    /// <summary>Types with animated letters: each key adds a Lottie animation of that letter before a blinking cursor.</summary>
    public class LottieFontViewGroup : FrameLayout
    {
        private const string SpaceTag = "Space";

        // One load per letter, shared by every press of that key, including presses made while it is still loading.
        private readonly Dictionary<string, Task<LottieComposition>> compositions = new(StringComparer.Ordinal);
        private readonly List<View> views = [];

        private LottieAnimationView? cursorView;

        public LottieFontViewGroup(Context context) : this(context, null, 0)
        {
        }

        public LottieFontViewGroup(Context context, IAttributeSet? attrs) : this(context, attrs, 0)
        {
        }

        public LottieFontViewGroup(Context context, IAttributeSet? attrs, int defStyleAttr) : base(context, attrs, defStyleAttr)
        {
            FocusableInTouchMode = true;
            AddCursor();
        }

        public override void AddView(View? child, int index)
        {
            base.AddView(child, index);
            if (child is null) return;
            if (index == -1)
                views.Add(child);
            else
                views.Insert(index, child);
        }

        protected override void OnMeasure(int widthMeasureSpec, int heightMeasureSpec)
        {
            base.OnMeasure(widthMeasureSpec, heightMeasureSpec);
            if (views.Count == 0)
                return;

            // Left padding for x and top padding for y (they were swapped), and measured widths: Width is still 0
            // for a view that has not been laid out yet.
            int currentX = PaddingLeft;
            int currentY = PaddingTop;
            foreach (var view in views)
            {
                if (!FitsOnCurrentLine(currentX, view))
                {
                    if (IsSpace(view))
                        continue;
                    currentX = PaddingLeft;
                    currentY += view.MeasuredHeight;
                }
                currentX += view.MeasuredWidth;
            }

            SetMeasuredDimension(MeasuredWidth, currentY + views[^1].MeasuredHeight * 2);
        }

        protected override void OnLayout(bool changed, int left, int top, int right, int bottom)
        {
            int currentX = PaddingLeft;
            int currentY = PaddingTop;
            foreach (var view in views)
            {
                if (!FitsOnCurrentLine(currentX, view))
                {
                    if (IsSpace(view))
                        continue;
                    currentX = PaddingLeft;
                    currentY += view.MeasuredHeight;
                }

                view.Layout(currentX, currentY, currentX + view.MeasuredWidth, currentY + view.MeasuredHeight);
                currentX += view.MeasuredWidth;
            }
        }

        public override IInputConnection? OnCreateInputConnection(EditorInfo? outAttrs)
        {
            if (outAttrs is not null)
            {
                outAttrs.ActionLabel = null;
                outAttrs.InputType = Android.Text.InputTypes.Null;
                outAttrs.ImeOptions = ImeFlags.NavigateNext;
            }
            return new BaseInputConnection(this, false);
        }

        public override bool OnCheckIsTextEditor() => true;

        public override bool OnKeyUp(Keycode keyCode, KeyEvent? e)
        {
            switch (keyCode)
            {
                case Keycode.Space:
                    AddBeforeCursor(CreateSpaceView());
                    return true;
                case Keycode.Del:
                    RemoveLastView();
                    return true;
            }

            if (e is null || !e.HasNoModifiers || keyCode < Keycode.A || keyCode > Keycode.Z)
                return base.OnKeyUp(keyCode, e);

            AddLetter(char.ToUpperInvariant((char)e.UnicodeChar));
            return true;
        }

        private async void AddCursor()
        {
            try
            {
                var composition = await LoadAsync("Mobilo/BlinkingCursor.json");
                cursorView = CreateAnimationView();
                cursorView.Composition = composition;
                cursorView.RepeatCount = LottieDrawable.Infinite; // Loop(true) is deprecated
                cursorView.PlayAnimation();
                AddView(cursorView);
            }
            catch (Exception ex)
            {
                Log.Warn("LottieSample", $"Could not load the cursor: {ex.Message}");
            }
        }

        private async void AddLetter(char letter)
        {
            // The letter's view goes in now, so letters keep the order they were typed even when an earlier one
            // is still loading; the animation is set once it has loaded.
            var letterView = CreateAnimationView();
            AddBeforeCursor(letterView);
            try
            {
                letterView.Composition = await LoadAsync($"Mobilo/{letter}.json");
                letterView.PlayAnimation();
            }
            catch (Exception ex)
            {
                Log.Warn("LottieSample", $"Could not load the letter {letter}: {ex.Message}");
                RemoveView(letterView);
                views.Remove(letterView);
            }
        }

        private Task<LottieComposition> LoadAsync(string fileName)
        {
            if (!compositions.TryGetValue(fileName, out var load))
            {
                load = LottieCompositionFactory.FromAssetAsync(Context!, fileName);
                compositions[fileName] = load;
            }
            return load;
        }

        private void AddBeforeCursor(View view)
        {
            if (cursorView is null)
                AddView(view);
            else
                AddView(view, IndexOfChild(cursorView));
        }

        private void RemoveLastView()
        {
            // The last view is the cursor once it has loaded; remove the one before it.
            int position = cursorView is null ? views.Count - 1 : views.Count - 2;
            if (position < 0) return;
            RemoveView(views[position]);
            views.RemoveAt(position);
        }

        private LottieAnimationView CreateAnimationView() => new(Context!)
        {
            LayoutParameters = new LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent),
        };

        private bool FitsOnCurrentLine(int currentX, View view) => currentX + view.MeasuredWidth < Width - PaddingRight;

        private static bool IsSpace(View view) => view.Tag?.ToString() == SpaceTag;

        private View CreateSpaceView() => new(Context!)
        {
            LayoutParameters = new LayoutParams(Resources!.GetDimensionPixelSize(Resource.Dimension.font_space_width), ViewGroup.LayoutParams.WrapContent),
            Tag = SpaceTag,
        };
    }
}
