using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public class LandmarkIndex
    {
        private const int Scale = ChartPage.CellsPerMetre;
        private readonly PaperNote[] _lower;
        private readonly PaperNote[] _upper;

        public LandmarkIndex()
        {
            _lower = new[]
            {
                Pin("лифт", 0, -13.69f),
                Pin("оружие", -3.25f, -8.13f),
                Pin("запасы", 3.25f, -8.13f),
                Pin("тир", -11.45f, .52f),
                Pin("двор", 0, 3.9f),
                Pin("лаз", 13.65f, .42f),
                Pin("балкон", 10.83f, -17.51f),
                Pin("щиток", 13.32f, -12.64f),
                Pin("подъезд 9", -11.45f, -16.95f),
                Pin("тупик", .54f, -17.46f)
            };
            _upper = new[]
            {
                Pin("лестница", -12.22f, -17.75f),
                Pin("кв. 34", -7.09f, -17.57f),
                Pin("телевизор", -5.86f, -21.14f),
                Pin("кровать", -3.49f, -23.82f),
                Pin("второй пролёт", .54f, -17.46f)
            };
        }

        public void NotePlaces(ChartPage page, int east, int north)
        {
            PaperNote[] sites = _lower;

            if (page.Level == 1)
            {
                sites = _upper;
            }
            else if (page.Level != 0)
            {
                return;
            }

            const int Distance = 4 * Scale;

            foreach (PaperNote place in sites)
            {
                int across = place.East - east;
                int along = place.North - north;

                if (across * across + along * along <= Distance * Distance)
                {
                    page.Describe(place);
                }
            }
        }

        private PaperNote Pin(string caption, float x, float z)
        {
            return new PaperNote(Mathf.FloorToInt(x * Scale), Mathf.FloorToInt(z * Scale), caption);
        }
    }
}
