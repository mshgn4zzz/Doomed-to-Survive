using System;
using Landing.Application;
using UnityEngine;

namespace Landing.Presentation
{
    public class ChartInk : IDisposable
    {
        private const int Side = 704;
        private const int Cells = ChartPage.CellsPerMetre;
        private const int Margin = 20;
        private readonly SurveyTile[] _tiles = new SurveyTile[Side * Side];
        private readonly Color32[] _colours = new Color32[Side * Side];
        private readonly byte[] _pencil = new byte[Side * Side];
        private readonly Texture2D _plot;
        private readonly Material _face;
        private ChartPage _page;
        private int _revision = -1;
        private int _left;
        private int _bottom;

        public ChartInk(Material material)
        {
            _face = material;
            _plot = new Texture2D(Side, Side, TextureFormat.RGBA32, false, true);
            _plot.name = "Graphite and red pencil";
            _plot.wrapMode = TextureWrapMode.Clamp;
            _plot.filterMode = FilterMode.Bilinear;
            _face.SetTexture("_Ink", _plot);
        }

        public void Draw(ChartPage page, Vector2 centre, float scale, bool isHere, Vector3 position, float angle)
        {
            int east = Mathf.FloorToInt(centre.x * Cells);
            int north = Mathf.FloorToInt(centre.y * Cells);
            bool isOutside = Mathf.Abs(east - (_left + Side / 2)) > Margin ||
                Mathf.Abs(north - (_bottom + Side / 2)) > Margin;

            if (page != _page || page.Revision != _revision || isOutside)
            {
                _left = east - Side / 2;
                _bottom = north - Side / 2;
                Paint(page);
            }

            if (isHere == false)
            {
                position = new Vector3(centre.x - 100, 0, centre.y - 100);
            }

            float radians = angle * Mathf.Deg2Rad;
            _face.SetVector("_Window", new Vector4(centre.x, centre.y, scale, 0));
            _face.SetVector("_Survey", new Vector4(position.x, position.z, Mathf.Sin(radians), Mathf.Cos(radians)));
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(_plot);
        }

        private void Paint(ChartPage page)
        {
            page.CopyWindow(_tiles, Side, _left, _bottom, _pencil);
            Array.Clear(_colours, 0, _colours.Length);

            for (int i = 0; i < _tiles.Length; i++)
            {
                SurveyTile tile = _tiles[i];

                if (tile == SurveyTile.Blank)
                {
                    _colours[i].a = _pencil[i];
                    continue;
                }

                Color32 colour = new Color32(255, 0, 0, _pencil[i]);

                if (tile == SurveyTile.Wall)
                {
                    colour.g = 255;
                }
                else if (tile == SurveyTile.Obstacle)
                {
                    colour.g = 127;
                }
                else if ((tile & SurveyTile.Stairs) != 0)
                {
                    colour.b = 255;
                }

                _colours[i] = colour;
            }

            _plot.SetPixels32(_colours);
            _plot.Apply(false);
            var region = new Vector4(_left / (float)Cells, _bottom / (float)Cells, Cells / (float)Side, 1f / Side);
            _face.SetVector("_Atlas", region);
            _revision = page.Revision;
            _page = page;
        }
    }
}
