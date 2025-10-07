using log4net;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Mail;
using System.Reflection;
using System.Net.Mime;

namespace Library
{
    public static class SmtpHelper
    {
        private static readonly ILog log = LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        private static string _sender;
        private static string _password;
        private static string _host;
        private static int _port;
        private static bool _ssl;
        private static bool _defaultCredentials;

        public static void Init(string sender, string password, string host, int port, bool ssl, bool defaultCredentials)
        {
            _sender = sender;
            _password = password;
            _host = host;
            _port = port;
            _ssl = ssl;
            _defaultCredentials = defaultCredentials;
        }

        /// <summary>
        /// Sends an email to all the e-mails in a list of e-mails.
        /// </summary>
        /// <param name="addresees"></param>
        public static void SendAllApprovers(List<string> addresees, string subject, string message)
        {
            foreach (string email in addresees)
            {
                if (IsValidEmail(email))
                {
                    SendEmail(email, subject, message);
                }
                else
                {
                    log.Info("Method: SendAllApprovers - Msg: Invalid Email");
                }
            }
        }

        /// <summary>
        /// Sends an e-mail
        /// </summary>
        /// <param name="addresee">The addresee that the e-mail will be sent to.</param>
        /// <param name="subj">The e-mail subject.</param>
        /// <param name="msg">The body of the e-mail.</param>
        /// <returns>Returns a boolean indicating if the process was successful.</returns>
        public static bool SendEmail(string addresee, string subj, string msg)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            try
            {
                MailMessage mail = MailMsg(addresee, subj, msg);
                SmtpClient client = GetClient();
                client.Send(mail);

                return true;
            }
            catch (Exception ex)
            {
                log.Error(string.Format(" Method: {0} - Error: {1}, addresee: {2}, subj: {3}, msg: {4}", methodName, ex.Message, addresee, subj, msg));
                return false;
            }
        }

        public static bool SendEmailWithFooterImage(string emailRecipient, string emailSubject, string emailBody, string footerImgPath)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            try
            {
                // Add Footer Image as a Linked Resource
                LinkedResource res = new LinkedResource(footerImgPath, new System.Net.Mime.ContentType("image/jpeg"));
                res.ContentId = Guid.NewGuid().ToString();

                // Append Footer Image to the Email Body
                string htmlBody = emailBody + @"<img src='cid:" + res.ContentId + @"'/>";
                AlternateView alternateView = AlternateView.CreateAlternateViewFromString(htmlBody, null, MediaTypeNames.Text.Html);
                alternateView.LinkedResources.Add(res);

                // Create Mail Message
                MailMessage mail = MailMsg(emailRecipient, emailSubject, emailBody);
                mail.AlternateViews.Add(alternateView);
                SmtpClient client = GetClient();

                // Send Email
                client.Send(mail);

                return true;
            }
            catch (Exception ex)
            {
                log.Error(string.Format(" Method: {0} - Error: {1}, addresee: {2}, subj: {3}, msg: {4}, img: {5}", methodName, ex.Message, emailRecipient, emailSubject, emailBody, footerImgPath));
                return false;
            }
        }
        /// <summary>
        /// Creates a SmtpClient with the appropriate settings.
        /// </summary>
        /// <returns>Returns a SmtpClient with the appropriate settings.</returns>
        public static SmtpClient GetClient()
        {
            SmtpClient smtpClient = new SmtpClient(_host)
            {
                EnableSsl = _ssl,
                UseDefaultCredentials = _defaultCredentials,
                Port = _port
            };
            if (!string.IsNullOrEmpty(_sender) && !string.IsNullOrEmpty(_password))
            {
                smtpClient.Credentials = new NetworkCredential(_sender, _password);
            }
            else
            {
                log.Info(string.Format(" Method: GetClient - Msg: One of the properties is null, _senderNull: {0}, _passwordNull: {1}", string.IsNullOrEmpty(_sender), string.IsNullOrEmpty(_password)));
            }

            return smtpClient;
        }

        /// <summary>
        /// Constructs the e-mail content.
        /// </summary>
        /// <param name="addresee">The address that the e-mail is going to.</param>
        /// <param name="subj">The subject of the e-mail.</param>
        /// <param name="msg">The body of the e-mail.</param>
        /// <returns>Returns a MailMessage object based on the parameters above.</returns>
        private static MailMessage MailMsg(string addresee, string subj, string msg)
        {
            MailMessage mail = new MailMessage
            {
                From = new MailAddress(_sender)
            };
            mail.To.Add(addresee);
            mail.Subject = subj;
            mail.Body = msg;
            mail.IsBodyHtml = true;

            return mail;
        }

        /// <summary>
        /// Checks if a string is an e-mail.
        /// </summary>
        /// <param name="email">The string that is to be validated.</param>
        /// <returns>Returns a boolean indicating if the input string is an e-mail.</returns>
        private static bool IsValidEmail(string email)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            bool valid = false;
            try
            {
                MailAddress addr = new MailAddress(email);
                valid = addr.Address == email;
            }
            catch (Exception ex)
            {
                log.Error(string.Format(" Method: {0} - Error: {1}, email: {2}", methodName, ex.Message, email));
            }

            return valid;
        }
    }
}