using UnityEngine;

namespace JP.MercatorVtol
{
    // Only the panel-facing coating follows the live livery. The steel, seals
    // and warning band keep their own material slots, including after rearming.
    public sealed class PortFinish : MonoBehaviour
    {
        public int source,target;
        public Renderer surface;
        Material last;
        bool tinted;

        internal void Apply(Material skin,MaterialPropertyBlock block)
        {
            if(!surface||!skin)return;
            if(last!=skin){
                var mats=surface.sharedMaterials;
                mats[target]=skin;
                surface.sharedMaterials=mats;
                last=skin;
            }
            if(block!=null||tinted)surface.SetPropertyBlock(block,target);
            tinted=block!=null;
        }
    }
}
