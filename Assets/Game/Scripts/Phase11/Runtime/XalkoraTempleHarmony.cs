using UnityEngine;
namespace Edrath.Xalkora
{
    public sealed partial class XalkoraMapArt
    {
        Material matchedTempleStone;
        Material MatchedTempleStone()
        {
            if(matchedTempleStone!=null)return matchedTempleStone;if(masonry==null)return null;
            matchedTempleStone=new Material(masonry){name="MatchedOchreMossTempleStone"};
            matchedTempleStone.SetVector("_StoneTint",new Vector4(.96f,1f,.68f,1));materials.Add(matchedTempleStone);return matchedTempleStone;
        }
    }
}
