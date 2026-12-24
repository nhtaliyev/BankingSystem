using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Html;

namespace BankingSystem.MVC.Helpers
{
    // Draws the fine-line rosette used on accounts, cards and the sign-in page, in the style of the security
    // pattern on a banknote. The same seed always gives the same rosette, so every account and card keeps its own.
    // Seeds are ids, never account or card numbers: the pattern must not reveal anything about the number.
    public static class Guilloche
    {
        private const int PointsPerPetal = 16;
        private const int Copies = 11;

        public static IHtmlContent Rosette(string id, int seed)
        {
            var random = new Random(unchecked(seed * 7919 + 17));

            var outerPetals = random.Next(7, 13);
            var innerPetals = random.Next(5, 9);

            var outer = Curve(outerPetals, 70, 14 + random.Next(0, 9), 6 + random.Next(0, 5), random.NextDouble() * Math.PI);
            var inner = Curve(innerPetals, 34, 9 + random.Next(0, 8), 3 + random.Next(0, 4), random.NextDouble() * Math.PI);

            var svg = new StringBuilder();
            svg.Append("<svg class=\"guilloche\" viewBox=\"-100 -100 200 200\" aria-hidden=\"true\" focusable=\"false\">");
            AppendBand(svg, $"{id}-outer", outer, outerPetals);
            AppendBand(svg, $"{id}-inner", inner, innerPetals);
            svg.Append("</svg>");

            return new HtmlString(svg.ToString());
        }

        // One closed curve, repeated at small rotations: the overlaps make the woven look.
        private static void AppendBand(StringBuilder svg, string id, string path, int petals)
        {
            svg.Append("<path id=\"").Append(id).Append("\" d=\"").Append(path).Append("\"/>");

            var step = 360.0 / petals / Copies;
            for (var i = 1; i < Copies; i++)
            {
                svg.Append("<use href=\"#").Append(id).Append("\" transform=\"rotate(")
                    .Append(Number(i * step, "0.##")).Append(")\"/>");
            }
        }

        private static string Curve(int petals, double radius, double wave, double ripple, double phase)
        {
            var path = new StringBuilder();
            var points = petals * PointsPerPetal;

            for (var i = 0; i < points; i++)
            {
                var angle = 2 * Math.PI * i / points;
                var r = radius + wave * Math.Cos(petals * angle) + ripple * Math.Cos(2 * petals * angle + phase);

                path.Append(i == 0 ? 'M' : 'L')
                    .Append(Number(r * Math.Cos(angle), "0.#")).Append(' ')
                    .Append(Number(r * Math.Sin(angle), "0.#"));
            }

            return path.Append('Z').ToString();
        }

        private static string Number(double value, string format) => value.ToString(format, CultureInfo.InvariantCulture);
    }
}
