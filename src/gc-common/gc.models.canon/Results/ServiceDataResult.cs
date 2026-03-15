using System;
using System.Collections.Generic;

namespace gc.models.canon.results {

    public class ServiceDataResult<T> {
        public required string ResultType {get; set;}
        public required string ResultDateTime {get; set;} // Iso8601 w timezone offset
        public required string HttpCode {get; set;}
        public int HttpStatusCode {get; set;}
        public bool IsRecordNotFound {get; set;}
        public required List<string> Messages {get; set; }
        public required T Data {get; set;}

        public static ServiceDataResult<T> Create(string resultType, string resultDateTime, string httpCode,
            List<string> messages, T data, bool isRecordNotFound = false){
            return new ServiceDataResult<T>{
                ResultType = resultType,
                ResultDateTime = resultDateTime,
                HttpCode = httpCode,
                //HttpStatusCode = Convert.ToInt16(httpCode),
                IsRecordNotFound = isRecordNotFound,
                Messages = messages,
                Data = data
            };
        }

        public bool IsSuccessful(){

            switch(HttpCode.ToLower()){
                case "ok":
                case "200":
                case "202":
                case "pending":
                case "created":
                case "posted":
                    return true;
                default:
                    return false;
            }
            //return (HttpCode.ToLower() == "ok");
            //return (HttpStatusCode >= 200 && HttpStatusCode < 300);
        }



    
    }
}