using Verse;

namespace VehicleCeArmorManualPatcher
{
    /// <summary>
    /// 在所有 mod 的 Def 与 XML patch 加载完毕之后执行一次，
    /// 把 ModSettings 里保存的数值回放到活 Def 上。
    /// </summary>
    [StaticConstructorOnStartup]
    public static class ModPostLoad
    {
        static ModPostLoad()
        {
            VehicleCeArmorManualPatcherMod.settings.PostLoad();
        }
    }
}
