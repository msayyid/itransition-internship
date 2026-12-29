namespace drawboard.Models;

// DTO: the JSON the browser sends to create a board: {name: ..., createdby: ....}
// only these two fields can come in; Id cna dates are decided by the SEVER

public record CreateBoardRequest(string Name, string CreatedBy);