using System.Xml.Serialization;
using Assets.Scripts.Objects;

namespace StationeersDeepCooling
{
    [XmlInclude(typeof(StructureSaveData))]
    public class DeepCoolerSaveData : StructureSaveData
    {
        [XmlElement]
        public int ColdMode;

        [XmlElement]
        public int HotMode;

        [XmlElement]
        public float TargetTemperature;

        [XmlElement]
        public double HeliumMoles;

        [XmlElement]
        public double ContaminantMoles;

        [XmlElement]
        public double StoredHeatJoules;
    }
}
