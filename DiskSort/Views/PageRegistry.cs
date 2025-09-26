using Avalonia.Controls;
using Avalonia.Controls.Templates;
using DiskSortMachine.APP.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.Views;

public class PageRegistry
{
    private readonly Dictionary<Type, Control> _viewCache = new();
    
    
    private readonly Dictionary<Type,Func<object,Control>> _factories = new();

    public void Add<TView, TViewModel>(Func<TViewModel> vmFactory)
    where TView: Control,new()
    where TViewModel: ViewModelBase
    {
        App.Core.IOC.AddSingleton<TView>(initializer: (oc, view) =>
            {
                view.DataContext = oc.Get<TViewModel>();
                if (view.DataContext is IInjectView injectView)
                    injectView.SetView(view);
            })
            .AddSingleton<TViewModel>(initializer: (oc, vm) => vm.SetBindViewKey(
                oc.GetKeyAndRegistrationInfo(typeof(TView), null, out _)));
        
        var vmType = typeof(TViewModel);
        _factories[vmType] = vm =>
        {
            if (_viewCache.TryGetValue(vmType, out var control))
            {
                control.DataContext = vm;
                return control;
            }

            var view = new TView()
            {
                DataContext = vm
            };

            if (vm is IInjectView injectView)
            {
                injectView.SetView(view);
            }
            _viewCache[vmType] = view;
            return view;
        };
    }

    public IDataTemplate ToDataTemplate()
    {
        return new FuncDataTemplate<object>((vm, __) =>
        {
            var type = vm.GetType();
            return _factories.TryGetValue(type, out var factory) ? factory(vm) : null;
        }, true);
    }
}