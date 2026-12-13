// Author : Romain Chevalier

namespace Com.IsartDigital
{
    public class WheelCollectible : Collectible
    {
        protected override void Collect()
        {
            base.Collect();
            OnWheelCollect?.Invoke();
        }

    }
}