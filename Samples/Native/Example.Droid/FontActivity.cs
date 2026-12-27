using Android.App;
using Android.OS;
using Android.Views;
using Android.Widget;
using AndroidX.AppCompat.App;

namespace LottieSamples.Droid
{
    [Activity(Label = "FontActivity")]
    public class FontActivity : AppCompatActivity, ViewTreeObserver.IOnGlobalLayoutListener
    {
        private ScrollView? scrollView;
        private LottieFontViewGroup? fontView;

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            SetContentView(Resource.Layout.activity_font);

            scrollView = FindViewById<ScrollView>(Resource.Id.scroll_view);
            fontView = FindViewById<LottieFontViewGroup>(Resource.Id.font_view);
            fontView?.ViewTreeObserver?.AddOnGlobalLayoutListener(this);
        }

        protected override void OnDestroy()
        {
            fontView?.ViewTreeObserver?.RemoveOnGlobalLayoutListener(this);
            base.OnDestroy();
        }

        public void OnGlobalLayout() => scrollView?.FullScroll(FocusSearchDirection.Down);
    }
}
