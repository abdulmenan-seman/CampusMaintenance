class ApiEndpoints {
  const ApiEndpoints._();

  static const authLogin = '/auth/login';
  static const authRefresh = '/auth/refresh';
  static const authRevoke = '/auth/revoke';
  static const authChangePassword = '/auth/change-password';

  static const myTickets = '/tickets/mine';
  static const reporterDashboard = '/dashboard/reporter';
  static const technicianDashboard = '/dashboard/technician';
  static const campuses = '/campuses';
  static const buildings = '/buildings';
  static const categories = '/categories';
  static const myTechnicianAssignments = '/technicians/me/assignments';
  static const notifications = '/notifications';

  static String ticket(String id) => '/tickets/$id';
  static String ticketHistory(String id) => '${ticket(id)}/history';
  static String ticketComments(String id) => '${ticket(id)}/comments';
  static String ticketAttachments(String id) => '${ticket(id)}/attachments';
  static String ticketReopenRequest(String id) =>
      '${ticket(id)}/reopen-requests';
  static String startWork(String id) => '${ticket(id)}/start-work';
  static String holdWork(String id) => '${ticket(id)}/hold';
  static String resumeWork(String id) => '${ticket(id)}/resume';
  static String workLogs(String id) => '${ticket(id)}/work-logs';
  static String completions(String id) => '${ticket(id)}/completions';
}
