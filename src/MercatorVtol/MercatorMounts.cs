using System;
using System.Collections.Generic;
using System.Linq;

namespace JP.MercatorVtol
{
    // Resolve the actual fittings on the cloned C-75. Extra cargo bays may
    // change both the count and the order of the donor's hardpoint sets.
    internal static class MercatorMounts
    {
        // The stock C-75 can acquire extra troop stations before we clone it.
        // Its infantry UI is bound to CargoJet1, not to our transport definitions.
        static bool InfantryStore(WeaponMount mount)
        {
            var id=mount ? mount.jsonKey : null;
            return id!=null && id.StartsWith("LEO_INF_",StringComparison.Ordinal) &&
                (id.EndsWith("_CARGO",StringComparison.Ordinal) || id.EndsWith("_CARGO_CHUTES",StringComparison.Ordinal));
        }

        static bool PassengerSlot(HardpointSet set)
        {
            const string prefix="Infantry Cargo ";
            var name=set?.name;
            if(name==null || !name.StartsWith(prefix,StringComparison.Ordinal) || name.Length==prefix.Length)return false;
            for(int i=prefix.Length;i<name.Length;i++)if(name[i]<'0'||name[i]>'9')return false;
            // Preserve unrelated stations with a similar label and any mixed-use bay.
            if(set.weaponOptions!=null && set.weaponOptions.Any(m=>m && !InfantryStore(m)))return false;
            return (set.weaponOptions!=null && set.weaponOptions.Any(InfantryStore)) ||
                (set.hardpoints!=null && set.hardpoints.Any(h=>h.transform && h.transform.name==name));
        }

        // Registration only. Never modify the donor's station array or mount assets.
        internal static void PrepareTransport(WeaponManager manager)
        {
            var original=manager.hardpointSets;
            var remove=Array.ConvertAll(original,PassengerSlot);
            var kept=new List<HardpointSet>(original.Length);
            var index=new int[original.Length];
            for(int i=0;i<original.Length;i++)
            {
                index[i]=remove[i] ? -1 : kept.Count;
                if(remove[i])continue;
                var set=original[i];
                if(set?.weaponOptions!=null && set.weaponOptions.Any(InfantryStore))
                    set.weaponOptions=set.weaponOptions.Where(m=>!InfantryStore(m)).ToList();
                kept.Add(set);
            }
            if(kept.Count==original.Length)return;
            foreach(var set in kept)
            {
                if(set?.precludingHardpointSets==null)continue;
                set.precludingHardpointSets=set.precludingHardpointSets
                    .Where(i=>i<index.Length && index[i]>=0).Select(i=>(byte)index[i]).ToList();
            }
            manager.hardpointSets=kept.ToArray();
        }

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
