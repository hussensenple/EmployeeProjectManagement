using Microsoft.EntityFrameworkCore;

namespace EmployeeProjectManagement
{
    // ============== 1. Models (Domain Classes) ==============
    public class Department
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public virtual ICollection<Employee> Employees { get; set; } = new List<Employee>();
    }

    public class Project
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public virtual ICollection<Employee> Employees { get; set; } = new List<Employee>();
    }

    public class Employee
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Salary { get; set; }

        public int? DepartmentId { get; set; }
        public virtual Department Department { get; set; }

        public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
    }

    // ============= 2. DbContext (Database Connection) =============
    public class AppDbContext : DbContext
    {
        public DbSet<Department> Departments { get; set; }
        public DbSet<Employee> Employees { get; set; }
        public DbSet<Project> Projects { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite("Data Source=CompanySystem.db");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Employee>()
                .HasMany(e => e.Projects)
                .WithMany(p => p.Employees);
                
            base.OnModelCreating(modelBuilder);
        }
    }

    // ============= 3. Program (Main Logic) =============
    class Program
    {
        static void Main(string[] args)
        {
            using (var context = new AppDbContext())
            {
                context.Database.EnsureCreated();
            }

            while (true)
            {
                Console.WriteLine("\n--- Employee & Project Management System ---");
                Console.WriteLine("1. Add Data (Dept, Emp, Project)");
                Console.WriteLine("2. Edit Employee (Change Data, Assign Dept/Project)");
                Console.WriteLine("3. Display All Data");
                Console.WriteLine("4. Delete Employee");
                Console.WriteLine("0. Exit");
                Console.Write("Enter your choice: ");
                
                string choice = Console.ReadLine();
                switch (choice)
                {
                    case "1": AddMenu(); break;
                    case "2": EditEmployeeMenu(); break;
                    case "3": DisplayAll(); break;
                    case "4": DeleteEmployee(); break;
                    case "0": return;
                    default: Console.WriteLine("Invalid choice!"); break;
                }
            }
        }

        static int GetIdFromUserSelection<T>(List<T> items, Func<T, int> idSelector, Func<T, string> displaySelector)
        {
            if (items.Count == 0)
            {
                Console.WriteLine("No data available.");
                return -1;
            }

            Dictionary<int, int> selectionMap = new Dictionary<int, int>();
            int serialNumber = 1;

            foreach (var item in items)
            {
                Console.WriteLine($"{serialNumber}- {displaySelector(item)}");
                selectionMap.Add(serialNumber, idSelector(item));
                serialNumber++;
            }

            Console.Write("Select a number from the list: ");
            if (int.TryParse(Console.ReadLine(), out int choice) && selectionMap.ContainsKey(choice))
            {
                return selectionMap[choice];
            }

            Console.WriteLine("Invalid selection.");
            return -1;
        }

        static void AddMenu()
        {
            Console.WriteLine("1. Add Department | 2. Add Project | 3. Add Employee");
            string ch = Console.ReadLine();
            
            using (var db = new AppDbContext())
            {
                if (ch == "1")
                {
                    Console.Write("Enter Department Name: ");
                    string name = Console.ReadLine();
                    db.Departments.Add(new Department { Name = name });
                    db.SaveChanges();
                    Console.WriteLine("Department added.");
                }
                else if (ch == "2")
                {
                    Console.Write("Enter Project Title: ");
                    string title = Console.ReadLine();
                    db.Projects.Add(new Project { Title = title });
                    db.SaveChanges();
                    Console.WriteLine("Project added.");
                }
                else if (ch == "3")
                {
                    Console.Write("Enter Employee Name: ");
                    string name = Console.ReadLine();
                    Console.Write("Enter Salary: ");
                    decimal.TryParse(Console.ReadLine(), out decimal salary);

                    db.Employees.Add(new Employee { Name = name, Salary = salary });
                    db.SaveChanges();
                    Console.WriteLine("Employee added.");
                }
            }
        }

        static void EditEmployeeMenu()
        {
            using (var db = new AppDbContext())
            {
                var emps = db.Employees.Include(e => e.Department).Include(e => e.Projects).ToList();
                int empId = GetIdFromUserSelection(emps, e => e.Id, e => e.Name);
                if (empId == -1) return;

                var empToEdit = db.Employees.Include(e => e.Projects).FirstOrDefault(e => e.Id == empId);

                Console.WriteLine("\n--- Old Data ---");
                Console.WriteLine($"Name: {empToEdit.Name}, Salary: {empToEdit.Salary}");
                
                Console.WriteLine("\nWhat to edit?");
                Console.WriteLine("1. Basic Data (Name/Salary)");
                Console.WriteLine("2. Assign to Department");
                Console.WriteLine("3. Assign to Project");
                Console.WriteLine("4. Remove from Project");
                string ch = Console.ReadLine();

                if (ch == "1")
                {
                    Console.Write("New Name: ");
                    empToEdit.Name = Console.ReadLine();
                    Console.Write("New Salary: ");
                    decimal.TryParse(Console.ReadLine(), out decimal newSal);
                    empToEdit.Salary = newSal;
                }
                else if (ch == "2")
                {
                    var depts = db.Departments.ToList();
                    Console.WriteLine("Select Department to assign:");
                    int deptId = GetIdFromUserSelection(depts, d => d.Id, d => d.Name);
                    if (deptId != -1) empToEdit.DepartmentId = deptId;
                }
                else if (ch == "3")
                {
                    var projs = db.Projects.ToList();
                    Console.WriteLine("Select Project to assign:");
                    int projId = GetIdFromUserSelection(projs, p => p.Id, p => p.Title);
                    if (projId != -1)
                    {
                        var projToAssign = db.Projects.Find(projId);
                        if(!empToEdit.Projects.Contains(projToAssign))
                            empToEdit.Projects.Add(projToAssign);
                    }
                }
                else if (ch == "4")
                {
                    var userProjs = empToEdit.Projects.ToList();
                    Console.WriteLine("Select Project to remove from:");
                    int projId = GetIdFromUserSelection(userProjs, p => p.Id, p => p.Title);
                    if (projId != -1)
                    {
                        var projToRemove = empToEdit.Projects.FirstOrDefault(p => p.Id == projId);
                        empToEdit.Projects.Remove(projToRemove);
                    }
                }

                db.SaveChanges();
                Console.WriteLine("Employee updated successfully.");
            }
        }

        static void DisplayAll()
        {
            using (var db = new AppDbContext())
            {
                Console.WriteLine("\n=== EMPLOYEES ===");
                var employees = db.Employees.Include(e => e.Department).Include(e => e.Projects).ToList();
                foreach (var e in employees)
                {
                    string deptName = e.Department != null ? e.Department.Name : "No Dept";
                    string projs = string.Join(", ", e.Projects.Select(p => p.Title));
                    Console.WriteLine($"- {e.Name} (Salary: {e.Salary}) | Dept: {deptName} | Projects: [{projs}]");
                }

                Console.WriteLine("\n=== DEPARTMENTS ===");
                var depts = db.Departments.Include(d => d.Employees).ToList();
                foreach (var d in depts)
                {
                    Console.WriteLine($"- {d.Name} (Has {d.Employees.Count} employees)");
                }

                Console.WriteLine("\n=== PROJECTS ===");
                var projects = db.Projects.Include(p => p.Employees).ToList();
                foreach (var p in projects)
                {
                    Console.WriteLine($"- {p.Title} (Has {p.Employees.Count} employees)");
                }
            }
        }

        static void DeleteEmployee()
        {
            using (var db = new AppDbContext())
            {
                var emps = db.Employees.ToList();
                int empId = GetIdFromUserSelection(emps, e => e.Id, e => e.Name);
                if (empId == -1) return;

                var empToDelete = db.Employees.Find(empId);
                db.Employees.Remove(empToDelete);
                db.SaveChanges();
                Console.WriteLine("Employee deleted.");
            }
        }
    }
}