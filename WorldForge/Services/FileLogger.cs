using Microsoft.Extensions.Logging;
namespace WorldForge.Services;
public sealed class FileLogger(string path):ILoggerProvider,ILogger
{
 private readonly object gate=new();
 public ILogger CreateLogger(string categoryName)=>this;
 public IDisposable? BeginScope<TState>(TState state) where TState:notnull=>null;
 public bool IsEnabled(LogLevel level)=>level>=LogLevel.Warning;
 public void Log<TState>(LogLevel level,EventId id,TState state,Exception? error,Func<TState,Exception?,string> format)
 {
    if(!IsEnabled(level))return;
    try{lock(gate)File.AppendAllText(path,$"{DateTime.Now:O} {level} {format(state,error)} {error}{Environment.NewLine}");}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 public void Dispose(){}
}