using Android.Content;
using Android.OS;
using Android.Views;
using AndroidX.RecyclerView.Widget;
using DialogFragment = AndroidX.Fragment.App.DialogFragment;

namespace LottieSamples.Droid
{
    /// <summary>Lists the JSON animations in the app's assets and returns the picked one as a fragment result.</summary>
    public class ChooseAssetDialogFragment : DialogFragment
    {
        public override View? OnCreateView(LayoutInflater? inflater, ViewGroup? container, Bundle? savedInstanceState)
        {
            var view = inflater!.Inflate(Resource.Layout.fragment_choose_asset, container, false)!;
            Dialog?.SetTitle("Choose an Asset");

            // The asset list is read once, not again each time the dialog starts.
            var adapter = new AssetsAdapter(AssetUtils.GetJsonAssets(RequireContext()!, string.Empty));
            adapter.ItemClick += Adapter_ItemClick;
            view.FindViewById<RecyclerView>(Resource.Id.recycler_view)!.SetAdapter(adapter);
            return view;
        }

        public override void OnStart()
        {
            base.OnStart();
            Dialog?.Window?.SetLayout(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent);
        }

        private void Adapter_ItemClick(object? sender, string fileName)
        {
            // Replaces TargetFragment.OnActivityResult, which AndroidX deprecated.
            var result = new Bundle();
            result.PutString(AnimationFragment.ExtraAnimationName, fileName);
            ParentFragmentManager!.SetFragmentResult(AnimationFragment.AssetRequestKey, result);
            Dismiss();
        }

        private sealed class AssetsAdapter(IReadOnlyList<string> files) : RecyclerView.Adapter
        {
            public event EventHandler<string>? ItemClick;

            public override int ItemCount => files.Count;

            public override RecyclerView.ViewHolder OnCreateViewHolder(ViewGroup parent, int viewType)
            {
                var view = LayoutInflater.From(parent.Context)!.Inflate(Resource.Layout.view_holder_file, parent, false)!;
                return new StringViewHolder(view, tag => ItemClick?.Invoke(this, tag));
            }

            public override void OnBindViewHolder(RecyclerView.ViewHolder holder, int position)
            {
                var fileName = files[position];
                ((StringViewHolder)holder).Bind(fileName, fileName);
            }
        }
    }
}
