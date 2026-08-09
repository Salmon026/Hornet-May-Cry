using FSMExpress.Common.Interfaces;

namespace FSMExpress.PlayMaker.Structs;
public class FsmGameObject : FsmObject, IFsmPlaymakerValuePreviewer
{
    public FsmGameObject()
    {
    }

    public FsmGameObject(IAssetField field) : base(field)
    {
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
