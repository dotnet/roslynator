// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;

namespace Roslynator.CommandLine;

/// <summary>
/// Represents an error that is caused by a user input, such as a path that does not exist.
/// Only the message is displayed to the user, stack trace is displayed only with diagnostic verbosity.
/// </summary>
internal class UserErrorException : Exception
{
    public UserErrorException()
    {
    }

    public UserErrorException(string message) : base(message)
    {
    }

    public UserErrorException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
