using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LupusMusic.Models
{
    internal class Logger
    {
        private string _source;
        private bool _isOkay;

        private List<string> _log;
        private List<int> _failedEntries;

        public Logger(string source)
        {
            _source = source;
            _log = new List<string>();
            _failedEntries = new List<int>();
            _isOkay = true;
            _log.Add($"[Entry : {_log.Count}] {DateTime.Now.ToString()} | Logger started for {_source} | IsOkay: {_isOkay}");
        }

        public async Task Log(string msg, Task t) 
        {
            _log.Add($"[Entry : {_log.Count}] {DateTime.Now.ToString()} | Source: {_source} | Task: {t} | Message: {msg} | IsOkay: {_isOkay} ");
            try 
            { 
                await t; 
            } catch {
                // Do nothing just catch the error to prevent crash
            }
            _isOkay = _isOkay && !t.IsFaulted;
            if (t.IsFaulted)
            {
                _failedEntries.Add(_log.Count - 1);
            }
        }

        public void LogMsg(string msg)
        {
            _log.Add($"[Entry : {_log.Count}] {DateTime.Now.ToString()} | Source: {_source} | Message: {msg} | IsOkay: {_isOkay} ");
        }

        public bool isOkay()
        {
            return _isOkay;
        }

        public string GetMostRecentFail()
        {
            if (_failedEntries.Count == 0) return $"{DateTime.Now.ToString()} | Source: {_source} | No failures recorded";
            return _log[_failedEntries[_failedEntries.Count - 1]];
        }

        public List<string> GetLog()
        {
            return _log;
        }

        public List<int> GetFails()
        {
            return _failedEntries; 
        }

        public void SetIsOkay(bool isOkay)
        {
            _isOkay = isOkay;
            _log.Add($"[Entry : {_log.Count}] {DateTime.Now.ToString()} | Source: {_source} | Message: IsOkay was changed to {isOkay} | IsOkay: {_isOkay} ");
        }
    }
}
