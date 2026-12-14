using BussTrack.Models;

namespace BussTrack.Tests;

/// <summary>O JSON de dados_app() (Supabase) passa para os modelos que os ecrãs já usam.</summary>
public class ServerTimetableTests
{
	// A forma exata de dados_app() (ver base-dados/migracoes/001_horarios.sql), em pequeno.
	const string Json = """
	{
	  "versao": 7,
	  "fonte": "PDFs da Ribatejana",
	  "notas": {
	    "A": { "texto": "Só em período escolar", "mostrar": true },
	    "N": { "texto": "Não se faz nos dias úteis de agosto", "mostrar": false }
	  },
	  "linhas": [
	    {
	      "numero": "903", "nome": "Granho ⇄ Vila Franca de Xira", "cor": "#22C55E",
	      "tracado": [[39.01, -8.70], [38.99, -8.80], [38.95, -8.98]],
	      "paragens": [
	        { "nome": "Granho", "lat": 39.01, "lon": -8.70 },
	        { "nome": "Samora Correia (Estação)", "lat": 38.93, "lon": -8.87 }
	      ],
	      "viagens": [
	        { "codigo": "903-U-1-2340-1", "dias": "uteis", "sentido": 1, "notas": "",
	          "horas": [["Vila Franca de Xira (Estação CP)", 1420], ["Samora Correia (Estação)", 1440], ["Granho", 1450]] },
	        { "codigo": "903-U-0-0515-1", "dias": "uteis", "sentido": 0, "notas": "AN",
	          "horas": [["Granho", 315], ["Samora Correia (Estação)", 335]] },
	        { "codigo": "903-F-0-0800-1", "dias": "fds", "sentido": 0, "notas": "",
	          "horas": [["Granho", 480], ["Samora Correia (Estação)", 500]] }
	      ]
	    }
	  ],
	  "paragens_mapa": [
	    { "osm_id": 10656447068, "nome": "EN 118 · Sophia de Mello Breyner", "rua": "EN 118",
	      "lat": 38.937, "lon": -8.863, "abrigo": true, "banco": false }
	  ]
	}
	""";

	static ServerTimetable Data => ServerTimetable.TryParse(Json) ?? throw new InvalidOperationException("TryParse devolveu null");

	[Fact]
	public void LeAVersao() => Assert.Equal(7, Data.Version);

	[Fact]
	public void AsViagensFicamPorOrdemDaHoraEmSamoraCorreia()
	{
		var line = Assert.Single(Data.ToLines());
		Assert.Equal("903", line.Number);
		Assert.Equal("Granho ⇄ Vila Franca de Xira", line.Name);
		Assert.Equal([335, 500, 1440], line.Trips.Select(t => (int)t.LocalStop.Time.TotalMinutes));
	}

	[Fact]
	public void AsHorasViramTimeSpanDesdeAMeiaNoite()
	{
		var trip = Data.ToLines()[0].Trips[0];
		Assert.Equal(TimeSpan.FromMinutes(315), trip.Stops[0].Time);
		Assert.Equal("Granho", trip.Stops[0].Name);
	}

	[Fact]
	public void ViagemDepoisDaMeiaNoite()
	{
		var late = Data.ToLines()[0].Trips[^1];
		Assert.Equal(new TimeSpan(24, 10, 0), late.Last.Time);
		Assert.Equal("00:10", late.Last.TimeText);
	}

	[Fact]
	public void AsNotasEOsDiasViramRegras()
	{
		var trips = Data.ToLines()[0].Trips;
		Assert.Equal(SchoolPeriod.School, trips[0].OnlyIn);
		Assert.True(trips[0].SkipsAugust);
		Assert.Equal("Só em período escolar", trips[0].Note); // a N não aparece
		Assert.Equal(ServiceDays.Weekends, trips[1].Days);
	}

	[Fact]
	public void OsPercursosTrazemCorTracadoEParagens()
	{
		var route = Assert.Single(Data.ToRoutes());
		Assert.Equal("903", route.Number);
		Assert.Equal("#22C55E", route.Color);
		Assert.Equal(3, route.Path.Count);
		Assert.Equal(new GeoPoint(39.01, -8.70), route.Path[0]);
		Assert.Equal(["Granho", "Samora Correia (Estação)"], route.Stops.Select(s => s.Name));
	}

	[Fact]
	public void AsParagensDoMapaSaoAsDoOpenStreetMap()
	{
		var stop = Assert.Single(Data.ToStops());
		Assert.Equal(10656447068, stop.OsmId);
		Assert.Equal("EN 118", stop.Street);
		Assert.True(stop.HasShelter);
		Assert.False(stop.HasBench);
	}

	[Fact]
	public void JsonCortado_DevolveNull() => Assert.Null(ServerTimetable.TryParse(Json[..(Json.Length / 2)]));

	[Fact]
	public void JsonSemLinhas_DevolveNull() => Assert.Null(ServerTimetable.TryParse("{}"));

	[Fact]
	public void TextoQueNaoEJson_DevolveNull() => Assert.Null(ServerTimetable.TryParse("<html>erro</html>"));
}
