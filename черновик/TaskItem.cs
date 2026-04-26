using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace черновик
{
    public class TaskItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }

        public int AssignedToEmployeeId { get; set; }
        public int CreatedByUserId { get; set; }

        public string AssignedToName { get; set; }
        public string CreatedByLogin { get; set; }

        public string Status { get; set; }
        public string CreatedAt { get; set; }
        public string DueDate { get; set; }
        public string ReportFileName { get; set; }
        public string ReportFilePath { get; set; }
        public string ReportSubmittedAt { get; set; }
        public string ReviewComment { get; set; }

        public string ReportStatus
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(ReportFileName))
                {
                    return "Отчёт прикреплён";
                }

                if (!string.IsNullOrWhiteSpace(ReportSubmittedAt))
                {
                    return "Файл удалён";
                }

                return "Отчёт не отправлен";
            }
        }
    }
}


