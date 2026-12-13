using System;
using System.Collections.Generic;
using System.Text;

namespace DeveloperChallenge.Validators
{
    public static class ValidationValues
    {
        public static readonly int MaxReferenceLength = 28; // Maximum length for a booking reference a quick run showed nothing over 21 characters, but we will allow for a few more characters in case of future changes.
        public static readonly int MinReferenceLength = 11; // Minimum length for a booking reference a quick run showed nothing less than 16 characters, but we will allow for a few less characters in case of future changes.
    }
}
