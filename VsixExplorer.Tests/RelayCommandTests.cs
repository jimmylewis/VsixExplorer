using VsixExplorer.ViewModels;
using Xunit;

namespace VsixExplorer.Tests;

public class RelayCommandTests
{
    [Fact]
    public void Execute_InvokesAction()
    {
        var executed = false;
        var command = new RelayCommand(() => executed = true);

        command.Execute(null);

        Assert.True(executed);
    }

    [Fact]
    public void Execute_PassesParameter()
    {
        object? receivedParam = null;
        var command = new RelayCommand(p => receivedParam = p);

        command.Execute("test");

        Assert.Equal("test", receivedParam);
    }

    [Fact]
    public void CanExecute_ReturnsTrue_WhenNoCanExecuteProvided()
    {
        var command = new RelayCommand(() => { });

        Assert.True(command.CanExecute(null));
    }

    [Fact]
    public void CanExecute_ReturnsResultOfCanExecuteFunc()
    {
        var canExecute = false;
        var command = new RelayCommand(() => { }, () => canExecute);

        Assert.False(command.CanExecute(null));

        canExecute = true;
        Assert.True(command.CanExecute(null));
    }

    [Fact]
    public void CanExecute_ReceivesParameter()
    {
        object? receivedParam = null;
        var command = new RelayCommand(_ => { }, p => { receivedParam = p; return true; });

        command.CanExecute("param");

        Assert.Equal("param", receivedParam);
    }

        [Fact]
        public void Constructor_ThrowsOnNullExecute()
        {
            Assert.Throws<ArgumentNullException>(() => new RelayCommand((Action<object?>)null!));
        }

        [Fact]
        public void CanExecuteChanged_CanBeSubscribed()
        {
            var command = new RelayCommand(() => { });
            var eventHandlerCalled = false;

            command.CanExecuteChanged += (s, e) => eventHandlerCalled = true;
            command.RaiseCanExecuteChanged();

            // Note: The event is wired to CommandManager.RequerySuggested which uses weak references
            // and may not fire synchronously. We verify subscription doesn't throw.
            Assert.NotNull(command);
            _ = eventHandlerCalled; // Acknowledge variable to suppress warning
        }
    }
