using Android.Content;
using Android.OS;
using Android.Views;
using AndroidX.RecyclerView.Widget;
using Com.Airbnb.Lottie;
using Fragment = AndroidX.Fragment.App.Fragment;

namespace LottieSamples.Droid
{
    public class ListFragment : Fragment
    {
        private readonly FileAdapter adapter = new();
        private LottieAnimationView? animationView;

        public override View? OnCreateView(LayoutInflater? inflater, ViewGroup? container, Bundle? savedInstanceState)
        {
            var view = inflater!.Inflate(Resource.Layout.fragment_list, container, false)!;

            animationView = view.FindViewById<LottieAnimationView>(Resource.Id.animation_view);
            view.FindViewById<RecyclerView>(Resource.Id.recycler_view)!.SetAdapter(adapter);
            adapter.ItemClick += Adapter_ItemClick;

            return view;
        }

        public override void OnDestroyView()
        {
            adapter.ItemClick -= Adapter_ItemClick; // the adapter outlives the view: do not keep the old view's handler
            base.OnDestroyView();
        }

        public override void OnStart()
        {
            base.OnStart();
            if (animationView is null) return;
            animationView.Progress = 0f;
            animationView.PlayAnimation();
        }

        public override void OnStop()
        {
            base.OnStop();
            animationView?.CancelAnimation();
        }

        private void Adapter_ItemClick(object? sender, string tag)
        {
            switch (tag)
            {
                case FileAdapter.TagViewer:
                    ShowFragment(new AnimationFragment());
                    break;
                case FileAdapter.TagTypography:
                    StartActivity(new Intent(RequireContext()!, typeof(FontActivity)));
                    break;
            }
        }

        private void ShowFragment(Fragment fragment)
        {
            ParentFragmentManager!.BeginTransaction()!
                .AddToBackStack(null)!
                .SetCustomAnimations(Resource.Animation.slide_in_right, Resource.Animation.hold, Resource.Animation.hold, Resource.Animation.slide_out_right)!
                .Remove(this)!
                .Replace(Resource.Id.content_2, fragment)!
                .Commit();
        }

        private sealed class FileAdapter : RecyclerView.Adapter
        {
            public const string TagViewer = "viewer";
            public const string TagTypography = "typography";

            private static readonly (string Title, string Tag)[] Items =
            [
                ("Animation Viewer", TagViewer),
                ("Animated Typography", TagTypography),
            ];

            public event EventHandler<string>? ItemClick;

            public override int ItemCount => Items.Length;

            public override RecyclerView.ViewHolder OnCreateViewHolder(ViewGroup parent, int viewType)
            {
                var view = LayoutInflater.From(parent.Context)!.Inflate(Resource.Layout.view_holder_file, parent, false)!;
                return new StringViewHolder(view, tag => ItemClick?.Invoke(this, tag));
            }

            public override void OnBindViewHolder(RecyclerView.ViewHolder holder, int position)
            {
                var (title, tag) = Items[position];
                ((StringViewHolder)holder).Bind(title, tag);
            }
        }
    }
}
