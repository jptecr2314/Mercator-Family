using System;
using System.Collections.Generic;
using System.Linq;

namespace JP.MercatorVtol
{
    // Resolve the actual fittings on the cloned C-75. Extra cargo bays may
    // change both the count and the order of the donor's hardpoint sets.
    internal static class MercatorMounts
    {
        internal static HardpointSet Find(HardpointSet[] sets,string socket,string store)
        {
            var found=sets.FirstOrDefault(s=>s?.hardpoints!=null && s.weaponOptions!=null &&
                s.hardpoints.Any(h=>h.transform && h.transform.name==socket) &&
                s.weaponOptions.Any(w=>w && w.jsonKey==store));
            return found??throw new InvalidOperationException("C-75 missing fitting "+socket+" for "+store);
        }

        internal static HardpointSet[] External(HardpointSet[] sets)
        {
            HardpointSet Select(string socket,string store)
            {
                var fit=Find(sets,socket,store);
                // These indices belong to the old bay layout. Replace only on the
                // cloned hardpoint, without mutating lists shared with the donor.
                fit.precludingHardpointSets=new List<byte>();
                fit.weaponOptions=fit.weaponOptions.Where(w=>!w||!w.Cargo).ToList();
                return fit;
            }
            return new[]{Select("jatoMount_FLL","JATO_F"),Select("jatoMount_RL","JATO_R"),
                Select("hardpoint_dorsal","Radar_CJ1")};
        }
    }
}
