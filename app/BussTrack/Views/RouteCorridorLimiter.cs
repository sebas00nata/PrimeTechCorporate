using Mapsui;
using Mapsui.Limiting;

namespace BussTrack.Views;

/// <summary>
/// Limite do mapa quando há uma rota escolhida: pode-se arrastar ao longo da linha e um pouco
/// para os lados, mas o centro nunca se afasta tanto que a linha saia do ecrã.
/// </summary>
/// <param name="path">Pontos da linha da rota, já em coordenadas do mapa.</param>
sealed class RouteCorridorLimiter(IReadOnlyList<MPoint> path) : IViewportLimiter
{
	/// <summary>
	/// Quanto o centro se pode afastar da linha, em fração de meio ecrã (a parte mais estreita).
	/// 0,6 deixa espreitar para os lados e a linha continua sempre à vista.
	/// </summary>
	const double MaxOffsetFraction = 0.6;

	readonly ViewportLimiter _zoomLimiter = new();

	public Viewport Limit(Viewport viewport, MRect? panBounds, MMinMax? zoomBounds)
	{
		// O zoom continua a ser limitado da forma normal; a caixa de arrastar não se usa aqui.
		viewport = _zoomLimiter.Limit(viewport, null, zoomBounds);
		if (path.Count == 0)
			return viewport;

		var (nearestX, nearestY) = NearestPointOnPath(viewport.CenterX, viewport.CenterY);
		var dx = viewport.CenterX - nearestX;
		var dy = viewport.CenterY - nearestY;
		var distance = Math.Sqrt(dx * dx + dy * dy);

		var halfScreen = Math.Min(viewport.Width, viewport.Height) / 2 * viewport.Resolution;
		var maxOffset = halfScreen * MaxOffsetFraction;
		if (distance <= maxOffset)
			return viewport;

		// Puxa o centro de volta até à beira do "corredor" à volta da linha.
		var factor = maxOffset / distance;
		return new Viewport(
			nearestX + dx * factor,
			nearestY + dy * factor,
			viewport.Resolution,
			viewport.Rotation,
			viewport.Width,
			viewport.Height);
	}

	/// <summary>O ponto da linha mais perto de (x, y). Os botões de zoom usam-no para fazer zoom em cima da linha.</summary>
	public (double X, double Y) NearestPointOnPath(double x, double y)
	{
		var best = (path[0].X, path[0].Y);
		var bestDistance = double.MaxValue;
		for (var i = 0; i < path.Count - 1; i++)
		{
			var a = path[i];
			var b = path[i + 1];
			var abX = b.X - a.X;
			var abY = b.Y - a.Y;
			var lengthSquared = abX * abX + abY * abY;
			var t = lengthSquared == 0 ? 0 : Math.Clamp(((x - a.X) * abX + (y - a.Y) * abY) / lengthSquared, 0, 1);
			var px = a.X + t * abX;
			var py = a.Y + t * abY;
			var d = (x - px) * (x - px) + (y - py) * (y - py);
			if (d < bestDistance)
			{
				bestDistance = d;
				best = (px, py);
			}
		}
		return best;
	}
}
