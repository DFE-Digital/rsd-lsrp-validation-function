using GovUK.Dfe.Lsrp.FileValidator.Models;

namespace GovUK.Dfe.Lsrp.FileValidator.Services;

public interface IDataValidator
{
    bool Validate(dynamic data, LocalAuthority localAuthority, List<string> errors);
}
