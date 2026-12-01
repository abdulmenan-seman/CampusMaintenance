import 'dart:typed_data';

import 'package:dio/dio.dart';

import '../../../../core/constants/api_endpoints.dart';
import '../../../reporter/data/models/reporter_ticket_models.dart';
import '../../../reporter/data/services/reporter_service.dart';
import '../models/technician_models.dart';

class TechnicianService {
  const TechnicianService(this._dio, this._reporterService);
  final Dio _dio;
  final ReporterService _reporterService;

  Future<TechnicianDashboardData> getDashboard() async {
    final response = await _dio.get(ApiEndpoints.technicianDashboard);
    return TechnicianDashboardData.fromJson(
      response.data as Map<String, dynamic>,
    );
  }

  Future<List<TechnicianAssignment>> getAssignments() async {
    final response = await _dio.get(ApiEndpoints.myTechnicianAssignments);
    return (response.data as List<dynamic>)
        .map(
          (item) => TechnicianAssignment.fromJson(item as Map<String, dynamic>),
        )
        .toList(growable: false);
  }

  Future<TicketDetails> getTicket(String ticketId) =>
      _reporterService.getTicket(ticketId);

  Future<List<TicketHistoryItem>> getHistory(String ticketId) =>
      _reporterService.getHistory(ticketId);

  Future<List<TicketAttachment>> getAttachments(String ticketId) =>
      _reporterService.getAttachments(ticketId);

  Future<void> startWork(String ticketId) async =>
      _dio.post(ApiEndpoints.startWork(ticketId));

  Future<void> putOnHold(String ticketId, String reason) async =>
      _dio.post(ApiEndpoints.holdWork(ticketId), data: {'reason': reason});

  Future<void> resumeWork(String ticketId) async =>
      _dio.post(ApiEndpoints.resumeWork(ticketId));

  Future<void> addWorkLog(String ticketId, WorkLogRequest request) async =>
      _dio.post(ApiEndpoints.workLogs(ticketId), data: request.toJson());

  Future<TicketAttachment> uploadCompletionEvidence(
    String ticketId,
    Uint8List bytes, {
    required String fileName,
    required String contentType,
  }) => _reporterService.uploadAttachment(
    ticketId,
    bytes,
    fileName: fileName,
    contentType: contentType,
  );

  Future<void> submitCompletion(
    String ticketId,
    CompletionRequest request,
  ) async =>
      _dio.post(ApiEndpoints.completions(ticketId), data: request.toJson());
}
