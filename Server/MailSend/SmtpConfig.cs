using System;
using System.Collections.Generic;
using System.Text;

namespace SMTPExample
{
    public class SmtpConfig
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public bool Ssl { get; set; }
    }
}
