using UnityEngine.UIElements;

namespace Earthflow.View
{
    /// <summary>The text and buttons of the tour.</summary>
    public sealed class TourCard
    {
        readonly Tour tour;
        readonly VisualElement card;
        readonly Label step, title, text, note;
        readonly Button back, next;

        public TourCard(VisualElement parent, Tour tour)
        {
            this.tour = tour;
            card = Controls.Box(parent, "tour", false);
            step = Controls.Text(card, "", "quiet");
            title = Controls.Text(card, "", "reading");
            text = Controls.Text(card, "", "story");
            note = Controls.Text(card, "Placeholder text", "quiet");
            VisualElement buttons = Controls.Box(card, "group", false);
            back = Add(buttons, "Back (B)", tour.Back);
            next = Add(buttons, "Next (N)", tour.Next);
            Add(buttons, "Leave (Esc)", tour.Leave);
        }

        static Button Add(VisualElement parent, string label, System.Action action)
        {
            var button = new Button(action) { text = label };
            button.AddToClassList("step");
            parent.Add(button);
            return button;
        }

        public void Show(bool allowed)
        {
            bool shown = allowed && tour.Running;
            Controls.Display(card, shown);
            if (!shown)
                return;
            Controls.Set(step, $"Jet stream tour, stop {tour.Index + 1} of {tour.Text.stops.Length}");
            Controls.Set(title, tour.Stop.title);
            Controls.Set(text, tour.Words());
            Controls.Display(note, tour.Text.placeholder);
            back.SetEnabled(tour.Index > 0);
            Controls.Set(next, tour.AtLast ? "Finish (N)" : "Next (N)");
        }
    }
}
