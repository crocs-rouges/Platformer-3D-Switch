// Author : Romain Chevalier

namespace Com.IsartDigital.StateMachine
{
    public interface IState
    {
        public void EnterState();
        public void UpdateState();
        public void ExitState();
    }
}