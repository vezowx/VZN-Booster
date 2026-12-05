using System.Collections.Generic;
using System.Linq;

namespace VznBooster.Core.Networking;

public static class GameCatalog
{
	public const string AwsEndpointsDocumentation = "https://docs.aws.amazon.com/general/latest/gr/ec2-service.html";

	public const int Port = 443;

	public static IReadOnlyList<GameProfile> All { get; } = new GameProfile[3]
	{
		new GameProfile("valorant", "Valorant", "There is no official, verified ping target for VALORANT available to VZN Booster. The match server is NOT measured.", new GameRegion[6]
		{
			Aws("br", "Brazil (BR)", "sa-east-1", "AWS datacenter in São Paulo"),
			Aws("latam", "Latin America (LATAM)", "sa-east-1", "AWS datacenter in São Paulo (approximation: the server can be in another city)"),
			Aws("na", "North America (NA)", "us-east-1", "AWS datacenter in Virginia"),
			Aws("eu", "Europe (EU)", "eu-central-1", "AWS datacenter in Frankfurt"),
			Aws("ap", "Asia-Pacific (AP)", "ap-southeast-1", "AWS datacenter in Singapore"),
			Aws("kr", "Korea (KR)", "ap-northeast-2", "AWS datacenter in Seoul")
		}),
		new GameProfile("rocketleague", "Rocket League", "There is no official, verified ping target for Rocket League available to VZN Booster. The match server is NOT measured.", new GameRegion[5]
		{
			Aws("sam", "South America (Brazil)", "sa-east-1", "AWS datacenter in São Paulo"),
			Aws("use", "US East", "us-east-1", "AWS datacenter in Virginia"),
			Aws("usw", "US West", "us-west-1", "AWS datacenter in California"),
			Aws("eu", "Europe", "eu-central-1", "AWS datacenter in Frankfurt"),
			Aws("oce", "Oceania", "ap-southeast-2", "AWS datacenter in Sydney")
		}),
		new GameProfile("fortnite", "Fortnite", "There is no official, verified ping target for Fortnite available to VZN Booster. The match server is NOT measured.", new GameRegion[6]
		{
			Aws("br", "Brazil", "sa-east-1", "AWS datacenter in São Paulo"),
			Aws("nae", "North America East", "us-east-1", "AWS datacenter in Virginia"),
			Aws("naw", "North America West", "us-west-1", "AWS datacenter in California"),
			Aws("eu", "Europe", "eu-central-1", "AWS datacenter in Frankfurt"),
			Aws("oce", "Oceania", "ap-southeast-2", "AWS datacenter in Sydney"),
			Aws("asia", "Asia", "ap-northeast-1", "AWS datacenter in Tokyo (approximation)")
		})
	};


	private static GameRegion Aws(string id, string name, string awsRegion, string reference)
	{
		return new GameRegion(id, name, "ec2." + awsRegion + ".amazonaws.com", reference + " (" + awsRegion + ")");
	}

	public static GameProfile? Find(string id)
	{
		string id2 = id;
		return All.FirstOrDefault((GameProfile g) => g.Id == id2);
	}
}
