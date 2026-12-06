using System;
namespace LogRush.Original {
    // A build resource selects the optional experiment; ordinary builds stay accessory-free.
    [Serializable] public sealed class BossLoadoutProfile {
        public const string ResourcePath="BossArena/LoadoutProfile";
        public const string VampireVersion="0.1.18-vampire";
        public bool vampireTooth;
        public string AccessoryKey=>vampireTooth?"acce12":"acce0";
        public string Variant=>vampireTooth?"vampire-tooth":"standard";
    }
}
