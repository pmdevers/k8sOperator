using Microsoft.Extensions.FileProviders;

namespace k8s.Frontman.Domain.Providers;

public interface IFileProviderFactory
{
    IFileProvider Create();
}
