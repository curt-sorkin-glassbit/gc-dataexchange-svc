using System;
using System.Collections.Generic;


namespace gc.models.canon.results {

    public class DbResult<T> {
        public T? Data {get; set;}
        public required string Status {get; set;}
        public bool HasError {get; set;}
        public bool IsRecordNotFound {get; set;}
        public bool IsVersionConflict {get; set;}
        public List<string> Messages {get; set;}

        public DbResult(){
            Status = "";
            Messages = new List<string>();
        }

        public static DbResult<T> Create(T data, string status, bool hasError = false, List<string>? messages = null, bool isRecordNotFound = false, bool isVersionConflict = false){
            return new DbResult<T>{
                Status = status,
                HasError = hasError,
                Messages = messages ?? new List<string>(),
                Data = data,
                IsRecordNotFound = isRecordNotFound,
                IsVersionConflict = isVersionConflict
            };
        }
    }
}