using Android.Views;
using Android.Widget;
using AndroidX.RecyclerView.Widget;

namespace LottieSamples.Droid
{
    public class StringViewHolder : RecyclerView.ViewHolder
    {
        private readonly TextView titleView;
        private string tag = string.Empty;

        public StringViewHolder(View view, Action<string> listener) : base(view)
        {
            titleView = view.FindViewById<TextView>(Resource.Id.title)!;
            // The tag is kept here instead of being read back from the first child's Java tag on every tap.
            view.Click += (_, _) => listener(tag);
        }

        public void Bind(string title, string tag)
        {
            titleView.Text = title;
            this.tag = tag;
        }
    }
}
