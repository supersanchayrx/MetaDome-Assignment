using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

[System.Serializable]
public class AIResponse
{
    [JsonProperty("style")]
    public string style;

    [JsonProperty("placements")]
    public PlacementData placements;

    [JsonProperty("wallColors")]
    public WallColors wallColors;
}

[System.Serializable]
public class WallColors
{
    [JsonProperty("frontWall")]
    public string frontWall;

    [JsonProperty("backWall")]
    public string backWall;

    [JsonProperty("leftWall")]
    public string leftWall;

    [JsonProperty("rightWall")]
    public string rightWall;
}

[System.Serializable]
public class PlacementData
{
    [JsonProperty("Lamp")]
    public JToken Lamp;

    [JsonProperty("Table")]
    public JToken Table;

    [JsonProperty("Chair")]
    public JToken Chair;

    [JsonProperty("Sofa")]
    public JToken Sofa;

    [JsonProperty("Painting")]
    public JToken Painting;

    public int[] GetIntArray(JToken token)
    {
        if (token == null) return null;
        if (token.Type == JTokenType.Array)
            return token.ToObject<int[]>();
        if (token.Type == JTokenType.Integer)
            return new int[] { token.Value<int>() };
        return null;
    }

    public int GetInt(JToken token, int fallback = 0)
    {
        if (token == null) return fallback;
        if (token.Type == JTokenType.Integer)
            return token.Value<int>();
        if (token.Type == JTokenType.Array && token.HasValues)
            return token[0].Value<int>();
        return fallback;
    }

    public string GetString(JToken token)
    {
        if (token == null) return null;
        if (token.Type == JTokenType.String)
            return token.Value<string>();
        return null;
    }
}
