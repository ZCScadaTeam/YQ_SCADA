namespace DiskSortMachine.APP.Tools;

public interface IInjectView
{
	public void SetView(object view);
}

public interface IInjectView<T> : IInjectView
{
	public T View { get; protected set; }

	void IInjectView.SetView(object view)
	{
		View = (T)view;
	}
}