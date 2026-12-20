# POSIX account lookups

Reference `Peachpie.Library.Posix` from the PHP project to enable
`posix_getpwuid()` and `posix_getgrgid()`.

The implementation reads `/etc/passwd` and `/etc/group` using managed I/O.
It supports local accounts, including the account databases commonly used in
containers. It does not query other name service providers, such as LDAP or NIS.
An unknown ID, an unreadable database, or a system without these files returns
`false`. No native library or process-wide identity changes are involved.

The remaining POSIX functions are outside this package's scope.
