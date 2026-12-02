//------------------------------------------------------------
// Shefu L3 demo. Port of StarForce's UIFormLogon logic.
// Validates the account / password pair (upstream uses a fixed test account).
//------------------------------------------------------------

using Godot;
using Shefu.Runtime;

namespace StarForce.UI
{
    /// <summary>
    /// 登录界面逻辑。
    /// </summary>
    [GlobalClass]
    public partial class UIFormLogonLogic : UIFormLogic
    {
        // Upstream StarForce accepts the account "Ellan" with password "625".
        private const string DefaultAccount = "Ellan";
        private const string DefaultPassword = "625";

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            GD.Print(string.Format("[Shefu Demo] UIFormLogon.OnOpen (serialId={0})", SerialId));
        }

        /// <summary>
        /// “登录”按钮：校验账号密码，成功则关闭并返回结果。
        /// </summary>
        public void OnLogon()
        {
            // L3 demo stub: no LineEdit wiring yet, so the logon always proceeds.
            // (Upstream accepts account "Ellan" / password "625" once input fields are connected.)
            bool valid = true;
            GD.Print(string.Format("[Shefu Demo] UIFormLogonLogic.OnLogon valid={0}", valid));
            UIForm.Close();
        }
    }
}
